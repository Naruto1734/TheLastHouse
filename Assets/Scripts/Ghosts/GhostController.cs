using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.Ghosts
{
    /// <summary>
    /// Server-authoritative ghost AI: patrol, investigate, chase, hide, ambush, vanish and jumpscare.
    /// Sight, hearing, flashlight attraction and unique per-ghost behaviors drive the FSM.
    /// Only the host runs this logic; clients receive transform + state replication.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(NetworkObject))]
    public class GhostController : NetworkBehaviour
    {
        [Header("Identity")]
        public GhostDefinition Definition;
        public GhostAIState State = GhostAIState.Patrol;
        public float DifficultyScale = 1f;

        [Header("Navigation")]
        public List<Transform> PatrolPoints = new List<Transform>();
        public Vector3 HomeSpawn;
        public int CurrentPatrolIndex;

        [Header("Replicated Visuals")]
        public readonly NetworkVariable<int> StateValue = new NetworkVariable<int>((int)GhostAIState.Patrol);
        public readonly NetworkVariable<bool> IsVisible = new NetworkVariable<bool>(true);
        public readonly NetworkVariable<int> TargetClientId = new NetworkVariable<int>(-1);
        public readonly NetworkVariable<int> GhostTypeValue = new NetworkVariable<int>((int)GhostType.Stalker);

        private NavMeshAgent agent;
        private Animator animator;
        private float senseTimer;
        private float destinationTimer;
        private float stateTimer;
        private float attackCooldown;
        private float vanishCooldown;
        private float mimicTimer;
        private Vector3 lastKnownPosition;
        private ulong chasedClient;
        private GhostVisuals visuals;
        private GameSessionState session;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            visuals = GetComponent<GhostVisuals>();
            session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            GhostTypeValue.OnValueChanged += HandleGhostTypeChanged;
            ApplyGhostType(GhostTypeValue.Value);
            enabled = IsServer;
            if (!IsServer) return;

            if (Definition == null) Definition = GhostDefinition.CreateDefaults()[0];
            if (session != null) DifficultyScale = GameConfig.DifficultyMultiplier((Difficulty)session.Difficulty.Value);
            agent.speed = Definition.PatrolSpeed * DifficultyScale;
            agent.angularSpeed = Definition.TurnSpeed * 120f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 0.45f;
            agent.autoBraking = true;
            agent.radius = Definition.Crawls ? 0.28f : 0.36f;
            agent.height = Definition.Crawls ? 0.75f : 1.85f;
            HomeSpawn = transform.position;
            lastKnownPosition = HomeSpawn;
            State = GhostAIState.Patrol;
            StateValue.Value = (int)State;
            PickNextPatrolPoint();
        }

        public override void OnNetworkDespawn()
        {
            GhostTypeValue.OnValueChanged -= HandleGhostTypeChanged;
            base.OnNetworkDespawn();
        }

        private void HandleGhostTypeChanged(int previous, int current) { ApplyGhostType(current); }

        public void Configure(GhostDefinition definition, List<Transform> patrolPoints, float difficultyScale)
        {
            Definition = definition;
            DifficultyScale = difficultyScale;
            PatrolPoints = patrolPoints != null ? new List<Transform>(patrolPoints) : new List<Transform>();
            if (IsServer) GhostTypeValue.Value = (int)definition.Type;
            ApplyGhostType((int)definition.Type);
        }

        private void ApplyGhostType(int typeIndex)
        {
            if (typeIndex < 0 || typeIndex >= 5) typeIndex = 0;
            GhostDefinition[] library = Resources.LoadAll<GhostDefinition>("Data/Ghosts");
            if (library == null || library.Length == 0) library = GhostDefinition.CreateDefaults();
            GhostDefinition def = GhostDefinition.Find((GhostType)typeIndex, library);
            if (def == null) return;
            Definition = def;
            if (visuals == null) visuals = GetComponent<GhostVisuals>();
            if (visuals != null) visuals.ApplyDefinition(def);
        }

        private void Update()
        {
            if (!IsServer || Definition == null || agent == null) return;

            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (vanishCooldown > 0f) vanishCooldown -= Time.deltaTime;
            stateTimer -= Time.deltaTime;

            senseTimer += Time.deltaTime;
            if (senseTimer >= 0.22f)
            {
                senseTimer = 0f;
                SensePlayers();
            }

            if (Definition.CanMimicVoice)
            {
                mimicTimer += Time.deltaTime;
                if (mimicTimer > 12f)
                {
                    mimicTimer = 0f;
                    BroadcastMimicLureClientRpc();
                }
            }

            destinationTimer += Time.deltaTime;
            bool refreshDestination = destinationTimer >= 0.38f;
            if (refreshDestination) destinationTimer = 0f;

            switch (State)
            {
                case GhostAIState.Patrol: UpdatePatrol(refreshDestination); break;
                case GhostAIState.Investigate: UpdateInvestigate(refreshDestination); break;
                case GhostAIState.Chase: UpdateChase(refreshDestination); break;
                case GhostAIState.Hide: UpdateHide(); break;
                case GhostAIState.Ambush: UpdateAmbush(refreshDestination); break;
                case GhostAIState.Vanish: UpdateVanish(); break;
                case GhostAIState.Jumpscare: UpdateJumpscare(); break;
                case GhostAIState.Stunned: UpdateStunned(); break;
            }

            if (StateValue.Value != (int)State) StateValue.Value = (int)State;
        }

        private struct Perception
        {
            public ulong ClientId;
            public Vector3 Position;
            public float Distance;
            public bool Visible;
            public bool Heard;
            public bool LightOn;
            public float Noise;
            public float Score;
        }

        private Perception BestPerception()
        {
            Perception best = new Perception();
            best.ClientId = ulong.MaxValue;
            best.Distance = float.MaxValue;
            best.Score = float.MaxValue;
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return best;

            Vector3 eye = transform.position + Vector3.up * (Definition.Crawls ? 0.45f : 1.55f);
            foreach (KeyValuePair<ulong, NetworkClient> pair in nm.ConnectedClients)
            {
                if (pair.Value.PlayerObject == null) continue;
                PlayerNetworkState ps = pair.Value.PlayerObject.GetComponent<PlayerNetworkState>();
                if (ps == null || ps.VitalState.Value != (int)PlayerVitalState.Alive) continue;

                Vector3 playerPos = pair.Value.PlayerObject.transform.position;
                float dist = Vector3.Distance(transform.position, playerPos);
                float sightRange = Definition.SightRange * DifficultyScale;
                float hearRange = Definition.HearingRange * (1f + ps.Noise.Value * 0.85f) * DifficultyScale;
                bool lightOn = ps.FlashlightOn.Value;
                float lightRange = Definition.LightAttractionRange * (lightOn ? 1f : 0f);

                bool visible = false;
                if (dist < sightRange)
                {
                    Vector3 toPlayer = (playerPos - eye).normalized;
                    float dot = Vector3.Dot(transform.forward, toPlayer);
                    float cosHalf = Mathf.Cos(Definition.SightAngle * 0.5f * Mathf.Deg2Rad);
                    bool inCone = dot >= cosHalf || dist < 3.2f;
                    if (inCone && HasLineOfSight(eye, playerPos + Vector3.up * 1.4f)) visible = true;
                }
                bool heard = dist < hearRange && ps.Noise.Value > 0.12f;
                bool attracted = Definition.Crawls ? false : (lightOn && dist < lightRange);
                if (!visible && !heard && !attracted) continue;

                float score = dist - (visible ? 6f : 0f) - (attracted ? 3f : 0f) - ps.Noise.Value * 4f;
                if (score < best.Score)
                {
                    best.ClientId = pair.Key;
                    best.Position = playerPos;
                    best.Distance = dist;
                    best.Visible = visible;
                    best.Heard = heard;
                    best.LightOn = lightOn;
                    best.Noise = ps.Noise.Value;
                    best.Score = score;
                }
            }
            return best;
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return true;
            RaycastHit hit;
            // Layer 0 architecture and layer 8 interactables block sight; layer 9 ghosts and layer 10 triggers ignored.
            int mask = (1 << 0) | (1 << 8);
            if (Physics.Raycast(from, dir / dist, out hit, dist - 0.25f, mask)) return false;
            return true;
        }

        private void SensePlayers()
        {
            Perception p = BestPerception();
            if (p.ClientId == ulong.MaxValue)
            {
                if (State == GhostAIState.Chase || State == GhostAIState.Ambush)
                {
                    SetState(GhostAIState.Investigate);
                    stateTimer = Definition.Type == GhostType.Stalker ? 9f : 4.5f;
                }
                return;
            }

            chasedClient = p.ClientId;
            lastKnownPosition = p.Position;
            TargetClientId.Value = p.ClientId <= int.MaxValue ? (int)p.ClientId : -1;

            // Shadow vanishes when a flashlight is pointed at it from close range
            if (Definition.Type == GhostType.Shadow && p.LightOn && p.Distance < 5.5f && vanishCooldown <= 0f)
            {
                SetState(GhostAIState.Vanish);
                vanishCooldown = Definition.VanishCooldown;
                stateTimer = 1.6f;
                return;
            }

            if (p.Distance <= Definition.JumpscareRange &&
                HasLineOfSight(transform.position + Vector3.up, p.Position + Vector3.up * 1.4f) &&
                attackCooldown <= 0f && IsVisible.Value)
            {
                TriggerJumpscare(p.ClientId);
                return;
            }

            if (State == GhostAIState.Hide || State == GhostAIState.Vanish || State == GhostAIState.Jumpscare) return;

            if (p.Visible || p.Heard || p.LightOn)
            {
                if (State != GhostAIState.Chase && State != GhostAIState.Ambush)
                {
                    SetState(GhostAIState.Chase);
                }
            }

            // Unique hiding/ambush behavior: Stalker and Mimic duck into cover before striking.
            if ((Definition.Type == GhostType.Stalker || Definition.Type == GhostType.Mimic) &&
                p.Distance < 7.5f && State == GhostAIState.Chase && stateTimer <= 0f && vanishCooldown <= 0f)
            {
                SetState(GhostAIState.Hide);
                stateTimer = Definition.HideDuration;
                vanishCooldown = Definition.VanishCooldown;
            }
        }

        private void SetState(GhostAIState next)
        {
            State = next;
            StateValue.Value = (int)next;
            stateTimer = next == GhostAIState.Hide ? Definition.HideDuration : (next == GhostAIState.Chase ? 5f : 2f);
            if (animator != null) animator.SetInteger("GhostState", (int)next);
        }

        private void UpdatePatrol(bool refresh)
        {
            agent.speed = Definition.PatrolSpeed * DifficultyScale;
            IsVisible.Value = true;
            if (!refresh) return;
            if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.9f))
            {
                PickNextPatrolPoint();
            }
        }

        private void PickNextPatrolPoint()
        {
            if (PatrolPoints.Count == 0)
            {
                agent.SetDestination(HomeSpawn);
                return;
            }
            CurrentPatrolIndex = Random.Range(0, PatrolPoints.Count);
            Vector3 dest = PatrolPoints[CurrentPatrolIndex].position;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(dest, out hit, 2.5f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }

        private void UpdateInvestigate(bool refresh)
        {
            agent.speed = Definition.PatrolSpeed * 1.45f * DifficultyScale;
            if (refresh) agent.SetDestination(lastKnownPosition);
            if (stateTimer <= 0f || (agent.hasPath && agent.remainingDistance < 1.2f))
            {
                SetState(GhostAIState.Patrol);
                PickNextPatrolPoint();
            }
        }

        private void UpdateChase(bool refresh)
        {
            agent.speed = Definition.ChaseSpeed * DifficultyScale;
            if (refresh)
            {
                Vector3 dest = lastKnownPosition;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(dest, out hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            }
            if (stateTimer <= 0f)
            {
                SetState(GhostAIState.Investigate);
                stateTimer = 4f;
            }
        }

        private void UpdateHide()
        {
            agent.isStopped = true;
            IsVisible.Value = false;
            if (stateTimer <= 0f)
            {
                agent.isStopped = false;
                IsVisible.Value = true;
                SetState(GhostAIState.Ambush);
                stateTimer = 4f;
            }
        }

        private void UpdateAmbush(bool refresh)
        {
            agent.isStopped = false;
            agent.speed = Definition.ChaseSpeed * 1.22f * DifficultyScale;
            if (refresh) agent.SetDestination(lastKnownPosition);
            if (stateTimer <= 0f) SetState(GhostAIState.Patrol);
        }

        private void UpdateVanish()
        {
            IsVisible.Value = false;
            if (stateTimer > 0.4f) return;
            IsVisible.Value = true;
            // Phantom / Shadow relocate to a patrol node near the last known position
            Vector3 best = HomeSpawn;
            float bestDist = float.MaxValue;
            for (int i = 0; i < PatrolPoints.Count; i++)
            {
                float d = Vector3.Distance(PatrolPoints[i].position, lastKnownPosition);
                if (d < bestDist && d > 2f)
                {
                    bestDist = d;
                    best = PatrolPoints[i].position;
                }
            }
            NavMeshHit hit;
            if (NavMesh.SamplePosition(best, out hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            SetState(GhostAIState.Investigate);
        }

        private void TriggerJumpscare(ulong targetClient)
        {
            SetState(GhostAIState.Jumpscare);
            stateTimer = 1.2f;
            attackCooldown = Definition.AttackCooldown;
            agent.isStopped = true;

            NetworkClient client;
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(targetClient, out client) && client.PlayerObject != null)
            {
                Vector3 toPlayer = client.PlayerObject.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toPlayer.normalized);

                PlayerNetworkState ps = client.PlayerObject.GetComponent<PlayerNetworkState>();
                if (ps != null)
                {
                    ps.ApplyGhostDamageServerRpc(Definition.Damage * DifficultyScale, (int)Definition.Type);
                }
                if (session != null) session.BroadcastJumpscare((int)Definition.Type, targetClient);
                TriggerJumpscareVisualClientRpc();
            }
        }

        private void UpdateJumpscare()
        {
            agent.isStopped = true;
            if (stateTimer <= 0f)
            {
                agent.isStopped = false;
                SetState(Definition.Teleports ? GhostAIState.Vanish : GhostAIState.Chase);
                if (Definition.Teleports) vanishCooldown = Definition.VanishCooldown;
                stateTimer = 1.1f;
            }
        }

        private void UpdateStunned()
        {
            agent.isStopped = true;
            if (stateTimer <= 0f)
            {
                agent.isStopped = false;
                SetState(GhostAIState.Patrol);
            }
        }

        [ClientRpc]
        private void TriggerJumpscareVisualClientRpc()
        {
            if (visuals != null) visuals.PlayJumpscare();
            TheLastHouse.Audio.AudioManager am = TheLastHouse.Audio.AudioManager.Instance;
            if (am != null) am.PlayAtPosition("jumpscare", transform.position);
        }

        [ClientRpc]
        private void BroadcastMimicLureClientRpc()
        {
            if (IsServer) return;
            TheLastHouse.Audio.AudioManager am = TheLastHouse.Audio.AudioManager.Instance;
            if (am != null) am.PlayAtPosition("whisper", transform.position);
        }
    }
}
