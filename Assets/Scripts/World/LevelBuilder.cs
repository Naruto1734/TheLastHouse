using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using TheLastHouse.Data;

namespace TheLastHouse.World
{
    /// <summary>
    /// Deterministic 3D level generator for THE LAST HOUSE.
    /// Builds a 3-storey abandoned mansion + basement + underground tunnel + abandoned playground,
    /// complete with real colliders, hinged doors, keys, fuses, puzzle, escape gate, patrol nodes
    /// and a runtime-baked NavMesh. Identical on all 5 clients for a fixed seed.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelBuilder : MonoBehaviour
    {
        [Header("Determinism")]
        public int Seed = 1947;
        public bool BuildOnStart = true;

        [Header("Dimensions")]
        public float CellSize = 6f;
        public float FloorHeight = 3.4f;
        public float WallHeight = 3.2f;
        public float WallThickness = 0.28f;
        public float BasementY = -3.4f;

        [Header("Overrides (optional)")]
        public Material WallMaterial;
        public Material FloorMaterial;
        public Material WoodMaterial;
        public Material MetalMaterial;
        public Material GlassMaterial;
        public Material DirtMaterial;
        public Material FoliageMaterial;

        [Header("Generated Data")]
        public Transform GeneratedRoot;
        public NavMeshSurface NavSurface;
        public List<Transform> GhostSpawnPoints = new List<Transform>();
        public List<Transform> PatrolPoints = new List<Transform>();
        public Vector3[] PlayerSpawns = new Vector3[GameConfig.MaxPlayers];

        private Material wallMat, floorMat, woodMat, metalMat, glassMat, dirtMat, barkMat, keyMat, fuseMat, glowMat;
        private int doorCounter;
        private int pickupCounter;
        private int lightBudget;
        private const int InteractLayer = 8;

        private void Start()
        {
            if (BuildOnStart) Build(Seed);
        }

        public void Build(int seed)
        {
            Seed = seed;
            System.Random rnd = new System.Random(seed);
            if (GeneratedRoot != null) Destroy(GeneratedRoot.gameObject);
            GeneratedRoot = new GameObject("GeneratedLevel").transform;
            GeneratedRoot.SetParent(transform, false);
            GhostSpawnPoints.Clear();
            PatrolPoints.Clear();
            doorCounter = 0;
            pickupCounter = 0;
            lightBudget = 3; // max 3 non-shadow practical flickering lights

            CreateMaterials();
            BuildMansion(rnd);
            BuildTunnel();
            BuildPlayground(rnd);
            BuildPlayerSpawns();
            BakeNavigation();
        }

        private void CreateMaterials()
        {
            wallMat = WallMaterial != null ? WallMaterial : GeometryFactory.Lit("TLH_WallPeeling", new Color(0.27f, 0.25f, 0.22f), 0f, 0.18f);
            floorMat = FloorMaterial != null ? FloorMaterial : GeometryFactory.Lit("TLH_WoodFloor", new Color(0.20f, 0.15f, 0.11f), 0f, 0.22f);
            woodMat = WoodMaterial != null ? WoodMaterial : GeometryFactory.Lit("TLH_RottenWood", new Color(0.15f, 0.11f, 0.08f), 0f, 0.14f);
            metalMat = MetalMaterial != null ? MetalMaterial : GeometryFactory.Lit("TLH_RustedMetal", new Color(0.22f, 0.21f, 0.20f), 0.55f, 0.35f);
            glassMat = GlassMaterial != null ? GlassMaterial : GeometryFactory.Lit("TLH_MoonGlass", new Color(0.14f, 0.19f, 0.25f), 0.1f, 0.75f, new Color(0.06f, 0.10f, 0.17f));
            dirtMat = DirtMaterial != null ? DirtMaterial : GeometryFactory.Lit("TLH_WetEarth", new Color(0.11f, 0.10f, 0.09f), 0f, 0.10f);
            barkMat = FoliageMaterial != null ? FoliageMaterial : GeometryFactory.Lit("TLH_DeadBark", new Color(0.12f, 0.10f, 0.09f), 0f, 0.08f);
            keyMat = GeometryFactory.Lit("TLH_BrassKey", new Color(0.78f, 0.62f, 0.24f), 0.85f, 0.45f);
            fuseMat = GeometryFactory.Lit("TLH_Fuse", new Color(0.82f, 0.78f, 0.62f), 0.3f, 0.35f);
            glowMat = GeometryFactory.Lit("TLH_RedGlow", new Color(0.55f, 0.05f, 0.06f), 0f, 0.4f, new Color(1.2f, 0.08f, 0.08f));
        }

        private void BuildMansion(System.Random rnd)
        {
            float h = CellSize * 3f; // 18 m
            float half = h * 0.5f;   // 9 m

            int[] floorOrder = { 0, -1, 1, 2 };
            int lockedOnGround = 0;
            for (int fi = 0; fi < floorOrder.Length; fi++)
            {
                int floor = floorOrder[fi];
                float y = floor < 0 ? BasementY : floor * FloorHeight;
                string prefix = floor < 0 ? "Basement" : ("Floor" + (floor + 1));
                bool hasStairHole = (floor != 2);

                if (hasStairHole) CreateFloorWithStairwell(prefix, y, half);
                else GeometryFactory.Box(prefix + "_Slab", new Vector3(0, y - 0.15f, 0), new Vector3(h + 0.4f, 0.3f, h + 0.4f), floorMat, GeneratedRoot);

                // Perimeter walls with windows
                BuildPerimeter(prefix, y, half, floor);

                // Interior partition walls forming 3x3 rooms
                for (int i = 1; i <= 2; i++)
                {
                    float line = -half + i * CellSize;
                    for (int c = 0; c < 3; c++)
                    {
                        float cellCenter = -half + (c + 0.5f) * CellSize;
                        int id = doorCounter;
                        bool locked = (floor == 0 && lockedOnGround < 3);
                        if (locked) lockedOnGround++;
                        Transform hinge = GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_PartX" + i + "_" + c,
                            new Vector3(cellCenter, y + WallHeight * 0.5f, line), CellSize - 0.1f,
                            WallHeight, WallThickness, wallMat, woodMat, 0f, true, true, InteractLayer);
                        AttachDoor(hinge, id, locked);
                        doorCounter++;
                    }
                    for (int c = 0; c < 3; c++)
                    {
                        float cellCenter = -half + (c + 0.5f) * CellSize;
                        Transform hinge = GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_PartZ" + i + "_" + c,
                            new Vector3(line, y + WallHeight * 0.5f, cellCenter), CellSize - 0.1f,
                            WallHeight, WallThickness, wallMat, woodMat, 90f, false, true, InteractLayer);
                        AttachDoor(hinge, doorCounter, false);
                        doorCounter++;
                    }
                }

                // Stairs between levels
                if (floor < 2)
                {
                    GeometryFactory.Stairs(GeneratedRoot, prefix + "_StairsToAbove",
                        new Vector3(0, y, -1.75f), Vector3.forward, 18, FloorHeight, 3.5f, woodMat);
                    GeometryFactory.Box(prefix + "_StairRailL", new Vector3(-1.25f, y + 1.6f, 0), new Vector3(0.1f, 1f, 3.6f), woodMat, GeneratedRoot);
                    GeometryFactory.Box(prefix + "_StairRailR", new Vector3(1.25f, y + 1.6f, 0), new Vector3(0.1f, 1f, 3.6f), woodMat, GeneratedRoot);
                }

                // Furniture & patrol points per room
                for (int gx = 0; gx < 3; gx++)
                {
                    for (int gz = 0; gz < 3; gz++)
                    {
                        float cx = -half + (gx + 0.5f) * CellSize;
                        float cz = -half + (gz + 0.5f) * CellSize;
                        if (gx == 1 && gz == 1) continue; // stairwell room
                        AddRoomFurniture(prefix + "_R" + gx + gz, new Vector3(cx, y, cz), rnd);
                        AddPatrolPoint(prefix + "_Patrol" + gx + gz, new Vector3(cx, y + 0.2f, cz));
                    }
                }

                // Ghost spawn points (one per floor and basement)
                AddGhostSpawn(prefix + "_GhostSpawn", new Vector3(-6.2f, y + 0.2f, -6.2f));
            }

            // Pitched roof (visual silhouette)
            GeometryFactory.Box("Roof_Slab", new Vector3(0, 2 * FloorHeight + WallHeight + 0.2f, 0),
                new Vector3(h + 0.8f, 0.28f, h + 0.8f), woodMat, GeneratedRoot);
            GeometryFactory.Box("Roof_Ridge", new Vector3(0, 2 * FloorHeight + WallHeight + 1.6f, 0),
                new Vector3(h + 0.6f, 0.24f, 0.45f), woodMat, GeneratedRoot);
            GeometryFactory.Box("Roof_SlopeN", new Vector3(0, 2 * FloorHeight + WallHeight + 0.9f, -4.6f),
                new Vector3(h + 0.6f, 0.22f, 9.8f), woodMat, GeneratedRoot).transform.localEulerAngles = new Vector3(-16f, 0, 0f);
            GeometryFactory.Box("Roof_SlopeS", new Vector3(0, 2 * FloorHeight + WallHeight + 0.9f, 4.6f),
                new Vector3(h + 0.6f, 0.22f, 9.8f), woodMat, GeneratedRoot).transform.localEulerAngles = new Vector3(16f, 0, 0f);

            // Grounds + dead trees around house
            GeometryFactory.Box("Mansion_Grounds", new Vector3(10f, -0.42f, 0), new Vector3(72f, 0.5f, 62f), dirtMat, GeneratedRoot);
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_NW", new Vector3(-14f, 0, -14f), 1.25f, barkMat);
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_NE", new Vector3(14f, 0, -14f), 1.05f, barkMat);
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_SW", new Vector3(-14f, 0, 13f), 1.35f, barkMat);
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_Yard", new Vector3(22f, 0, 11f), 0.95f, barkMat);

            // Key / fuse / battery pickups and fuse box puzzle
            CreatePickup(0, InteractableKind.Key, "Mansion Key", new Vector3(6f, 0.95f, -6f));
            CreatePickup(1, InteractableKind.Key, "Attic Key", new Vector3(-6f, 2 * FloorHeight + 0.95f, -6f));
            CreatePickup(2, InteractableKind.Fuse, "Fuse A", new Vector3(6f, FloorHeight + 0.95f, 6f));
            CreatePickup(3, InteractableKind.Fuse, "Fuse B", new Vector3(36f, 0.95f, 4f));
            CreatePickup(4, InteractableKind.Battery, "Battery", new Vector3(-6f, FloorHeight + 0.95f, 6f));
            CreatePickup(5, InteractableKind.Battery, "Battery", new Vector3(0f, BasementY + 0.95f, 6f));
            CreatePickup(6, InteractableKind.Battery, "Battery", new Vector3(-6f, 0.95f, 6f));
            CreateFuseBox(new Vector3(2.4f, BasementY + 1.45f, -8.65f));
        }

        private void CreateFloorWithStairwell(string prefix, float y, float half)
        {
            float holeX = 1.4f, holeZ = 1.9f;
            float wSide = half - holeX;
            float dSide = half - holeZ;
            GeometryFactory.Box(prefix + "_SlabW", new Vector3(-holeX - wSide * 0.5f, y - 0.15f, 0),
                new Vector3(wSide + 0.2f, 0.3f, half * 2f + 0.4f), floorMat, GeneratedRoot);
            GeometryFactory.Box(prefix + "_SlabE", new Vector3(holeX + wSide * 0.5f, y - 0.15f, 0),
                new Vector3(wSide + 0.2f, 0.3f, half * 2f + 0.4f), floorMat, GeneratedRoot);
            GeometryFactory.Box(prefix + "_SlabN", new Vector3(0, y - 0.15f, -holeZ - dSide * 0.5f),
                new Vector3(holeX * 2f, 0.3f, dSide + 0.2f), floorMat, GeneratedRoot);
            GeometryFactory.Box(prefix + "_SlabS", new Vector3(0, y - 0.15f, holeZ + dSide * 0.5f),
                new Vector3(holeX * 2f, 0.3f, dSide + 0.2f), floorMat, GeneratedRoot);
        }

        private void BuildPerimeter(string prefix, float y, float half, int floor)
        {
            float wallY = y + WallHeight * 0.5f;
            float len = half * 2f;
            // North wall (basement opens into the underground tunnel)
            if (floor == -1)
            {
                Transform tunnelHinge = GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_TunnelDoor",
                    new Vector3(0, wallY, -half), len, WallHeight, WallThickness, wallMat, woodMat, 0f, true, true, InteractLayer);
                AttachDoor(tunnelHinge, doorCounter, false);
                doorCounter++;
            }
            else
            {
                GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_North", new Vector3(0, wallY, -half),
                    len, WallHeight, WallThickness, wallMat, woodMat, 0f, true, false, InteractLayer);
            }
            // South wall (front door on ground floor only)
            if (floor == 0)
            {
                Transform frontHinge = GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_SouthDoor",
                    new Vector3(0, wallY, half), len, WallHeight, WallThickness, wallMat, woodMat, 0f, true, true, InteractLayer);
                AttachDoor(frontHinge, doorCounter, false);
                doorCounter++;
            }
            else
            {
                GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_South", new Vector3(0, wallY, half),
                    len, WallHeight, WallThickness, wallMat, woodMat, 0f, true, false, InteractLayer);
            }
            // West and East walls
            GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_West", new Vector3(-half, wallY, 0),
                len, WallHeight, WallThickness, wallMat, woodMat, 0f, false, false, InteractLayer);
            GeometryFactory.WallWithDoor(GeneratedRoot, prefix + "_East", new Vector3(half, wallY, 0),
                len, WallHeight, WallThickness, wallMat, woodMat, 0f, false, false, InteractLayer);

            if (floor >= 0)
            {
                GeometryFactory.Window(GeneratedRoot, prefix + "_WinW", new Vector3(-half - 0.02f, y + 1.75f, -4.5f), false, woodMat, glassMat);
                GeometryFactory.Window(GeneratedRoot, prefix + "_WinE", new Vector3(half + 0.02f, y + 1.75f, 4.5f), false, woodMat, glassMat);
                GeometryFactory.Window(GeneratedRoot, prefix + "_WinN", new Vector3(-4.5f, y + 1.75f, -half - 0.02f), true, woodMat, glassMat);
            }
        }

        private void AttachDoor(Transform hinge, int id, bool locked)
        {
            if (hinge == null) return;
            InteractableDoor door = hinge.gameObject.AddComponent<InteractableDoor>();
            door.DoorId = id;
            door.HingePivot = hinge;
            door.IsLocked = locked;
        }

        private void AddRoomFurniture(string name, Vector3 center, System.Random rnd)
        {
            int choice = rnd.Next(0, 4);
            Vector3 offset = new Vector3(1.4f, 0f, 1.2f);
            if (choice == 0)
            {
                GeometryFactory.Table(GeneratedRoot, name + "_Table", center + offset, woodMat);
                GeometryFactory.Chair(GeneratedRoot, name + "_Chair", center + offset + new Vector3(0, 0, 0.75f), 180f, woodMat);
            }
            else if (choice == 1)
            {
                GeometryFactory.Box(name + "_Bed", center + offset + Vector3.up * 0.28f, new Vector3(1.15f, 0.55f, 2.0f), woodMat, GeneratedRoot);
                GeometryFactory.Box(name + "_Mattress", center + offset + Vector3.up * 0.65f, new Vector3(1.05f, 0.22f, 1.9f), wallMat, GeneratedRoot);
            }
            else if (choice == 2)
            {
                GeometryFactory.Box(name + "_Shelf", center + new Vector3(2.45f, 1.05f, -1.5f), new Vector3(0.45f, 2.1f, 1.5f), woodMat, GeneratedRoot);
                GeometryFactory.Box(name + "_Crate", center + new Vector3(-1.5f, 0.35f, 1.5f), new Vector3(0.7f, 0.7f, 0.7f), woodMat, GeneratedRoot);
            }
            else
            {
                GeometryFactory.Box(name + "_CrateA", center + new Vector3(-1.6f, 0.35f, -1.4f), new Vector3(0.8f, 0.7f, 0.8f), woodMat, GeneratedRoot);
                GeometryFactory.Box(name + "_CrateB", center + new Vector3(-1.5f, 0.95f, -1.35f), new Vector3(0.6f, 0.5f, 0.6f), woodMat, GeneratedRoot);
                GeometryFactory.Cylinder(name + "_Barrel", center + new Vector3(1.7f, 0.5f, 1.4f), new Vector3(0.55f, 1f, 0.55f), metalMat, GeneratedRoot);
            }
        }

        private void BuildTunnel()
        {
            float y = BasementY;
            float w = 3.0f, h = 2.7f;
            // North corridor from basement door to z = -26
            for (float z = -9.5f; z >= -26f; z -= 3.5f)
            {
                TunnelSegment(new Vector3(0, y, z), new Vector3(w, h, 3.55f), true, "Tunnel_N_" + z);
            }
            // East corridor from x = 0 to x = 34 at z = -26
            for (float x = 1.8f; x <= 34f; x += 3.5f)
            {
                TunnelSegment(new Vector3(x, y, -26f), new Vector3(3.55f, h, w), false, "Tunnel_E_" + x);
            }
            // South corridor up to playground shed at z = -2
            for (float z = -24.5f; z <= -2f; z += 3.5f)
            {
                TunnelSegment(new Vector3(34f, y, z), new Vector3(w, h, 3.55f), true, "Tunnel_S_" + z);
            }
            // Tunnel ascent stairs to playground ground level (y=0)
            GeometryFactory.Stairs(GeneratedRoot, "Tunnel_ExitStairs", new Vector3(34f, y, -5.5f),
                Vector3.forward, 18, -BasementY, 3.6f, floorMat);

            AddPatrolPoint("Tunnel_Patrol1", new Vector3(0, y + 0.2f, -17f));
            AddPatrolPoint("Tunnel_Patrol2", new Vector3(17f, y + 0.2f, -26f));
            AddPatrolPoint("Tunnel_Patrol3", new Vector3(34f, y + 0.2f, -17f));
            AddGhostSpawn("Tunnel_GhostSpawn", new Vector3(6f, y + 0.2f, -26f));
        }

        private void TunnelSegment(Vector3 c, Vector3 size, bool alongZ, string name)
        {
            GeometryFactory.Box(name + "_Floor", c + Vector3.up * -0.15f,
                new Vector3(size.x, 0.3f, size.z), dirtMat, GeneratedRoot);
            GeometryFactory.Box(name + "_Ceiling", c + Vector3.up * (size.y + 0.1f),
                new Vector3(size.x, 0.25f, size.z), floorMat, GeneratedRoot);
            if (alongZ)
            {
                GeometryFactory.Box(name + "_WallL", c + new Vector3(-size.x * 0.5f, size.y * 0.5f, 0),
                    new Vector3(0.25f, size.y, size.z), wallMat, GeneratedRoot);
                GeometryFactory.Box(name + "_WallR", c + new Vector3(size.x * 0.5f, size.y * 0.5f, 0),
                    new Vector3(0.25f, size.y, size.z), wallMat, GeneratedRoot);
            }
            else
            {
                GeometryFactory.Box(name + "_WallN", c + new Vector3(0, size.y * 0.5f, -size.z * 0.5f),
                    new Vector3(size.x, size.y, 0.25f), wallMat, GeneratedRoot);
                GeometryFactory.Box(name + "_WallS", c + new Vector3(0, size.y * 0.5f, size.z * 0.5f),
                    new Vector3(size.x, size.y, 0.25f), wallMat, GeneratedRoot);
            }
            GeometryFactory.Box(name + "_Rib", c + new Vector3(0, size.y - 0.15f, 0),
                alongZ ? new Vector3(size.x, 0.18f, 0.22f) : new Vector3(0.22f, 0.18f, size.z), metalMat, GeneratedRoot);
            if (lightBudget > 0 && ((int)Math.Abs(c.x + c.z) % 7 == 0))
            {
                AddFlickerLight(name + "_Lamp", c + new Vector3(0, size.y - 0.35f, 0), new Color(0.9f, 0.25f, 0.18f));
                lightBudget--;
            }
        }

        private void BuildPlayground(System.Random rnd)
        {
            Vector3 origin = new Vector3(34f, 0f, 0f);
            GeometryFactory.Box("Playground_Ground", origin + Vector3.up * -0.22f, new Vector3(26f, 0.45f, 28f), dirtMat, GeneratedRoot);

            // Chain-link style fence perimeter
            for (int x = -12; x <= 12; x += 4)
            {
                GeometryFactory.Cylinder("FencePost_N_" + x, origin + new Vector3(x, 1.1f, -13f), new Vector3(0.12f, 2.2f, 0.12f), metalMat, GeneratedRoot);
                GeometryFactory.Cylinder("FencePost_S_" + x, origin + new Vector3(x, 1.1f, 13f), new Vector3(0.12f, 2.2f, 0.12f), metalMat, GeneratedRoot);
            }
            GeometryFactory.Box("FenceRail_N", origin + new Vector3(0, 2.05f, -13f), new Vector3(24.2f, 0.09f, 0.09f), metalMat, GeneratedRoot);
            GeometryFactory.Box("FenceRail_S", origin + new Vector3(0, 2.05f, 13f), new Vector3(24.2f, 0.09f, 0.09f), metalMat, GeneratedRoot);

            // Swing set with two animated seats
            GeometryFactory.Box("Swing_Top", origin + new Vector3(-5f, 3.1f, 4f), new Vector3(4.2f, 0.16f, 0.18f), metalMat, GeneratedRoot);
            GeometryFactory.Cylinder("Swing_LegL", origin + new Vector3(-7f, 1.55f, 4f), new Vector3(0.14f, 3.1f, 0.14f), metalMat, GeneratedRoot).transform.localEulerAngles = new Vector3(0, 0, 12f);
            GeometryFactory.Cylinder("Swing_LegR", origin + new Vector3(-3f, 1.55f, 4f), new Vector3(0.14f, 3.1f, 0.14f), metalMat, GeneratedRoot).transform.localEulerAngles = new Vector3(0, 0, -12f);
            for (int s = 0; s < 2; s++)
            {
                float sx = -6f + s * 2f;
                GameObject swingPivot = new GameObject("SwingPivot_" + s);
                swingPivot.transform.SetParent(GeneratedRoot, false);
                swingPivot.transform.localPosition = origin + new Vector3(sx, 3.02f, 4f);
                GeometryFactory.Cylinder("Swing_ChainL_" + s, new Vector3(-0.32f, -1.1f, 0), new Vector3(0.04f, 2.2f, 0.04f), metalMat, swingPivot.transform);
                GeometryFactory.Cylinder("Swing_ChainR_" + s, new Vector3(0.32f, -1.1f, 0), new Vector3(0.04f, 2.2f, 0.04f), metalMat, swingPivot.transform);
                GeometryFactory.Box("Swing_Seat_" + s, new Vector3(0, -2.2f, 0), new Vector3(0.78f, 0.08f, 0.36f), woodMat, swingPivot.transform);
                AnimatedProp anim = swingPivot.AddComponent<AnimatedProp>();
                anim.Motion = AnimatedProp.MotionKind.Swing;
                anim.Amplitude = 16f + rnd.Next(-4, 5);
                anim.Speed = 0.85f + s * 0.14f;
                anim.PhaseOffset = s * 1.6f;
            }

            // Slide
            GeometryFactory.Box("Slide_Platform", origin + new Vector3(5f, 1.8f, 5f), new Vector3(1.4f, 0.14f, 1.4f), metalMat, GeneratedRoot);
            GeometryFactory.Box("Slide_Chute", origin + new Vector3(5f, 1.0f, 7.4f), new Vector3(1.1f, 0.1f, 4.6f), metalMat, GeneratedRoot).transform.localEulerAngles = new Vector3(-22f, 0, 0);
            GeometryFactory.Box("Slide_Ladder", origin + new Vector3(5f, 0.9f, 3.7f), new Vector3(1.1f, 0.1f, 2.9f), metalMat, GeneratedRoot).transform.localEulerAngles = new Vector3(34f, 0, 0);

            // Merry-go-round
            GameObject carousel = new GameObject("CarouselPivot");
            carousel.transform.SetParent(GeneratedRoot, false);
            carousel.transform.localPosition = origin + new Vector3(5f, 0.4f, -4f);
            GeometryFactory.Cylinder("Carousel_Deck", Vector3.zero, new Vector3(3.2f, 0.16f, 3.2f), metalMat, carousel.transform);
            GeometryFactory.Cylinder("Carousel_Pole", Vector3.up * 0.55f, new Vector3(0.16f, 1.1f, 0.16f), metalMat, carousel.transform);
            AnimatedProp spin = carousel.AddComponent<AnimatedProp>();
            spin.Motion = AnimatedProp.MotionKind.Spin;
            spin.Amplitude = 14f;

            // Seesaw
            GameObject seesaw = new GameObject("SeesawPivot");
            seesaw.transform.SetParent(GeneratedRoot, false);
            seesaw.transform.localPosition = origin + new Vector3(-5f, 0.65f, -5f);
            GeometryFactory.Box("Seesaw_Beam", Vector3.zero, new Vector3(0.4f, 0.14f, 4.4f), woodMat, seesaw.transform);
            GeometryFactory.Box("Seesaw_Fulcrum", Vector3.down * 0.35f, new Vector3(0.5f, 0.6f, 0.4f), metalMat, seesaw.transform);
            AnimatedProp seesawAnim = seesaw.AddComponent<AnimatedProp>();
            seesawAnim.Motion = AnimatedProp.MotionKind.Seesaw;
            seesawAnim.Amplitude = 9f;
            seesawAnim.Speed = 0.55f;

            // Dead trees
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_PG1", origin + new Vector3(-10f, 0f, -10f), 1.2f, barkMat);
            GeometryFactory.DeadTree(GeneratedRoot, "DeadTree_PG2", origin + new Vector3(10f, 0f, 9f), 1.0f, barkMat);

            // Escape shed and gate
            GeometryFactory.Box("Shed_Floor", origin + new Vector3(0, -0.1f, -2f), new Vector3(5.4f, 0.25f, 5.4f), woodMat, GeneratedRoot);
            GeometryFactory.Box("Shed_WallL", origin + new Vector3(-2.6f, 1.5f, -2f), new Vector3(0.25f, 3f, 5.4f), wallMat, GeneratedRoot);
            GeometryFactory.Box("Shed_WallR", origin + new Vector3(2.6f, 1.5f, -2f), new Vector3(0.25f, 3f, 5.4f), wallMat, GeneratedRoot);
            GeometryFactory.Box("Shed_WallBack", origin + new Vector3(0, 1.5f, -4.6f), new Vector3(5.4f, 3f, 0.25f), wallMat, GeneratedRoot);
            GeometryFactory.Box("Shed_Roof", origin + new Vector3(0, 3.1f, -2f), new Vector3(5.8f, 0.25f, 5.8f), woodMat, GeneratedRoot);

            GameObject gate = GeometryFactory.Box("EscapeGate_Leaf", origin + new Vector3(0, 1.4f, 0.6f),
                new Vector3(3.2f, 2.8f, 0.22f), metalMat, GeneratedRoot, false, InteractLayer);
            gate.AddComponent<EscapeGate>();
            GameObject lamp = GeometryFactory.Sphere("EscapeGate_Lamp", origin + new Vector3(0, 2.85f, 0.9f),
                new Vector3(0.28f, 0.28f, 0.28f), glowMat, GeneratedRoot, false, InteractLayer);
            EscapeGate escapeGate = gate.GetComponent<EscapeGate>();
            escapeGate.GateLight = lamp.GetComponent<MeshRenderer>();

            AddPatrolPoint("Playground_Patrol1", origin + new Vector3(-5f, 0.2f, 4f));
            AddPatrolPoint("Playground_Patrol2", origin + new Vector3(5f, 0.2f, -4f));
            AddPatrolPoint("Playground_Patrol3", origin + new Vector3(0, 0.2f, -1f));
            AddGhostSpawn("Playground_GhostSpawn", origin + new Vector3(-7f, 0.2f, -7f));
        }

        private void CreatePickup(int id, InteractableKind kind, string label, Vector3 pos)
        {
            GameObject root = new GameObject("Pickup_" + id + "_" + label.Replace(" ", ""));
            root.transform.SetParent(GeneratedRoot, false);
            root.transform.localPosition = pos;
            root.layer = InteractLayer;
            Material m = kind == InteractableKind.Key ? keyMat : (kind == InteractableKind.Fuse ? fuseMat : glowMat);
            if (kind == InteractableKind.Key)
            {
                GeometryFactory.Box("Key_Bow", new Vector3(-0.12f, 0, 0), new Vector3(0.22f, 0.22f, 0.06f), m, root.transform, false, InteractLayer);
                GeometryFactory.Box("Key_Shaft", new Vector3(0.11f, 0, 0), new Vector3(0.32f, 0.06f, 0.06f), m, root.transform, false, InteractLayer);
                GeometryFactory.Box("Key_Bit", new Vector3(0.2f, -0.07f, 0), new Vector3(0.06f, 0.14f, 0.06f), m, root.transform, false, InteractLayer);
            }
            else if (kind == InteractableKind.Fuse)
            {
                GeometryFactory.Cylinder("Fuse_Body", Vector3.zero, new Vector3(0.13f, 0.36f, 0.13f), m, root.transform);
                GeometryFactory.Cylinder("Fuse_CapTop", Vector3.up * 0.2f, new Vector3(0.15f, 0.07f, 0.15f), metalMat, root.transform);
                GeometryFactory.Cylinder("Fuse_CapBot", Vector3.down * 0.2f, new Vector3(0.15f, 0.07f, 0.15f), metalMat, root.transform);
            }
            else
            {
                GeometryFactory.Box("Battery_Body", Vector3.zero, new Vector3(0.22f, 0.38f, 0.16f), glowMat, root.transform, false, InteractLayer);
            }
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.55f, 0.55f, 0.55f);
            col.isTrigger = false;
            InteractablePickup item = root.AddComponent<InteractablePickup>();
            item.PickupId = id;
            item.Kind = kind;
            item.ItemLabel = label;
            pickupCounter++;
        }

        private void CreateFuseBox(Vector3 pos)
        {
            GameObject cab = GeometryFactory.Box("FuseBox_Cabinet", pos, new Vector3(0.9f, 1.2f, 0.28f), metalMat, GeneratedRoot, false, InteractLayer);
            Renderer[] lamps = new Renderer[2];
            lamps[0] = GeometryFactory.Box("FuseBox_LampA", pos + new Vector3(-0.2f, 0.25f, -0.18f),
                new Vector3(0.14f, 0.14f, 0.08f), glowMat, GeneratedRoot, false, InteractLayer).GetComponent<MeshRenderer>();
            lamps[1] = GeometryFactory.Box("FuseBox_LampB", pos + new Vector3(0.2f, 0.25f, -0.18f),
                new Vector3(0.14f, 0.14f, 0.08f), glowMat, GeneratedRoot, false, InteractLayer).GetComponent<MeshRenderer>();
            FuseBoxPuzzle puzzle = cab.AddComponent<FuseBoxPuzzle>();
            puzzle.PuzzleId = 0;
            puzzle.StatusLamps = lamps;
        }

        private void AddFlickerLight(string name, Vector3 pos, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(GeneratedRoot, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 9f;
            l.intensity = 1.2f;
            l.shadows = LightShadows.None;
            FlickeringLight flick = go.AddComponent<FlickeringLight>();
            flick.Target = l;
            flick.BaseIntensity = 1.2f;
        }

        private void AddPatrolPoint(string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(GeneratedRoot, false);
            go.transform.localPosition = pos;
            PatrolPoints.Add(go.transform);
        }

        private void AddGhostSpawn(string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(GeneratedRoot, false);
            go.transform.localPosition = pos;
            GhostSpawnPoints.Add(go.transform);
        }

        private void BuildPlayerSpawns()
        {
            PlayerSpawns = new Vector3[GameConfig.MaxPlayers];
            PlayerSpawns[0] = new Vector3(-2f, 0.25f, 6f);
            PlayerSpawns[1] = new Vector3(-0.8f, 0.25f, 6.5f);
            PlayerSpawns[2] = new Vector3(0.8f, 0.25f, 6.5f);
            PlayerSpawns[3] = new Vector3(2f, 0.25f, 6f);
            PlayerSpawns[4] = new Vector3(0f, 0.25f, 4.5f);
        }

        private void BakeNavigation()
        {
            if (NavSurface == null)
            {
                NavSurface = GeneratedRoot.gameObject.AddComponent<NavMeshSurface>();
            }
            NavSurface.collectObjects = CollectObjects.Children;
            // Uses agent type 0 (Humanoid) from ProjectSettings/NavMeshAreas.asset.
            NavSurface.agentTypeID = 0;
            NavSurface.BuildNavMesh();
        }
    }
}
