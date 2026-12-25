// Minimal, faithful Unity 6 + Netcode for GameObjects + URP + Lobby/Relay API stubs.
// Used ONLY by Tools/compile_check.ps1 to validate C# syntax and types offline with csc.exe.
// Never placed in Assets/.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute {}
    [AttributeUsage(AttributeTargets.Class)] public class AddComponentMenu : Attribute { public AddComponentMenu(string s) {} }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) {} }
    [AttributeUsage(AttributeTargets.Class)] public class DisallowMultipleComponent : Attribute {}
    [AttributeUsage(AttributeTargets.Class)] public class ExecuteAlways : Attribute {}
    [AttributeUsage(AttributeTargets.Class)] public class ExecuteInEditMode : Attribute {}
    [AttributeUsage(AttributeTargets.Field)] public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) {} }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) {} }
    [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) {} }
    [AttributeUsage(AttributeTargets.Field)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) {} }
    [AttributeUsage(AttributeTargets.Field)] public class SpaceAttribute : Attribute { public SpaceAttribute() {} public SpaceAttribute(float f) {} }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; public int order; }
    [AttributeUsage(AttributeTargets.Method)] public class ContextMenu : Attribute { public ContextMenu(string s) {} }
    public enum HideFlags { None, HideInHierarchy, DontSave }
    public enum Space { World, Self }
    public enum RuntimePlatform { Android, IOS, WindowsPlayer, OSXPlayer, LinuxPlayer }
    public enum ForceMode { Force, Acceleration, Impulse, VelocityChange }

    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        public static T Instantiate<T>(T original) where T : Object { return original; }
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot) where T : Object { return original; }
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot, Transform parent) where T : Object { return original; }
        public static void Destroy(Object obj) {}
        public static void Destroy(Object obj, float delay) {}
        public static void DontDestroyOnLoad(Object obj) {}
        public static T FindObjectOfType<T>() where T : Object { return null; }
        public enum FindObjectsSortMode { None = 0, InstanceID = 1 }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object { return new T[0]; }
        public static T FindFirstObjectByType<T>() where T : Object { return null; }
        public static List<T> FindObjectsOfTypeAll<T>() where T : Object { return new List<T>(); }
    }
    public class Shader : Object { public static Shader Find(string name) { return null; } }
    public class Sprite : Object {}
    public class Texture : Object {}
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() { return new T(); }
    }
    public class GameObject : Object
    {
        public string tag;
        public int layer;
        public bool activeSelf, activeInHierarchy, isStatic;
        public Transform transform;
        public GameObject() { transform = new Transform(); }
        public GameObject(string n) { name = n; transform = new Transform(); }
        public void SetActive(bool v) { activeSelf = v; }
        public bool CompareTag(string t) { return tag == t; }
        public T AddComponent<T>() where T : Component, new() { return new T(); }
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type t) { return null; }
        public T[] GetComponents<T>() { return new T[0]; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public static GameObject Find(string name) { return null; }
        public static GameObject FindGameObjectWithTag(string tag) { return null; }
        public static GameObject[] FindGameObjectsWithTag(string tag) { return new GameObject[0]; }
        public static GameObject CreatePrimitive(PrimitiveType t) { return new GameObject(); }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform;
        public string tag;
        public T GetComponent<T>() { return default(T); }
        public Component GetComponent(Type t) { return null; }
        public T[] GetComponents<T>() { return new T[0]; }
        public T GetComponentInChildren<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public T GetComponentInParent<T>() { return default(T); }
        public bool CompareTag(string t) { return false; }
    }
    public class Behaviour : Component
    {
        public bool enabled = true;
        public bool isActiveAndEnabled = true;
    }
    public class Coroutine {}
    public class WaitForSeconds { public WaitForSeconds(float s) {} }
    public class WaitForEndOfFrame {}
    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) { return null; }
        public Coroutine StartCoroutine(string name) { return null; }
        public void StopCoroutine(Coroutine c) {}
        public void StopAllCoroutines() {}
        public void Invoke(string method, float time) {}
        public void InvokeRepeating(string method, float time, float repeatRate) {}
        public void CancelInvoke() {}
    }
    public class Transform : Component
    {
        public Vector3 position, localPosition, localScale, localEulerAngles, eulerAngles, lossyScale;
        public Quaternion rotation, localRotation;
        public Vector3 forward, right, up;
        public Transform parent;
        public int childCount;
        public void SetParent(Transform p) {}
        public void SetParent(Transform p, bool worldPositionStays) {}
        public void LookAt(Vector3 target) {}
        public void LookAt(Transform target) {}
        public void Rotate(Vector3 eulers, Space relativeTo = Space.Self) {}
        public void Rotate(float x, float y, float z, Space relativeTo = Space.Self) {}
        public Transform GetChild(int i) { return null; }
        public Transform Find(string n) { return null; }
        public Vector3 TransformPoint(Vector3 p) { return p; }
        public Vector3 InverseTransformPoint(Vector3 p) { return p; }
        public Vector3 TransformDirection(Vector3 d) { return d; }
        public Vector3 InverseTransformDirection(Vector3 d) { return d; }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) {}
    }
    public class RectTransform : Transform { public Vector2 anchorMin, anchorMax, sizeDelta, anchoredPosition, offsetMin, offsetMax; public Vector2 pivot; }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y); } }
        public float sqrMagnitude { get { return x * x + y * y; } }
        public Vector2 normalized { get { float m = magnitude; return m > 0 ? new Vector2(x / m, y / m) : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float d) { return new Vector2(a.x * d, a.y * d); }
        public static Vector2 ClampMagnitude(Vector2 v, float max) { return v.sqrMagnitude > max * max ? v.normalized * max : v; }
        public static float Distance(Vector2 a, Vector2 b) { return (a - b).magnitude; }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; this.z = 0; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public static Vector3 down { get { return new Vector3(0, -1, 0); } }
        public static Vector3 forward { get { return new Vector3(0, 0, 1); } }
        public static Vector3 right { get { return new Vector3(1, 0, 0); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y + z * z); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public Vector3 normalized { get { float m = magnitude; return m > 0 ? new Vector3(x / m, y / m, z / m) : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float maxDelta) { return Lerp(a, b, maxDelta); }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public static Vector3 Project(Vector3 v, Vector3 onNormal) { return v; }
        public static Vector3 Cross(Vector3 lhs, Vector3 rhs) { return new Vector3(lhs.y * rhs.z - lhs.z * rhs.y, lhs.z * rhs.x - lhs.x * rhs.z, lhs.x * rhs.y - lhs.y * rhs.x); }
        public static float Dot(Vector3 lhs, Vector3 rhs) { return lhs.x * rhs.x + lhs.y * rhs.y + lhs.z * rhs.z; }
        public static Vector3 ClampMagnitude(Vector3 v, float max) { return v.sqrMagnitude > max * max ? v.normalized * max : v; }
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity { get { return new Quaternion(); } }
        public static Quaternion Euler(float x, float y, float z) { return identity; }
        public static Quaternion Euler(Vector3 v) { return identity; }
        public static Quaternion LookRotation(Vector3 forward) { return identity; }
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) { return identity; }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float maxDegrees) { return a; }
        public static Quaternion AngleAxis(float angle, Vector3 axis) { return identity; }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
        public Vector3 eulerAngles { get { return Vector3.zero; } }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0, 1); } }
        public static Color red { get { return new Color(1, 0, 0, 1); } }
        public static Color operator *(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a * f); }
        public static Color clear { get { return new Color(0, 0, 0, 0); } }
        public static Color Lerp(Color a, Color b, float t) { return a; }
        public Color32 ToColor32() { return new Color32(); }
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public static Rect zero { get { return new Rect(0, 0, 0, 0); } }
        public bool Contains(Vector2 p) { return false; }
    }
    public struct Bounds { public Vector3 center, extents, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; extents = s * 0.5f; } }
    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d; }
        public Vector3 GetPoint(float d) { return origin + direction * d; }
    }
    public struct LayerMask { public int value; public static implicit operator int(LayerMask m) { return m.value; } public static implicit operator LayerMask(int v) { return new LayerMask { value = v }; } }
    public struct RaycastHit
    {
        public Vector3 point, normal;
        public float distance;
        public Collider collider;
        public Transform transform;
        public Rigidbody rigidbody;
    }
    public static class Mathf
    {
        public const float PI = 3.14159265f, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1e-5f, Infinity = float.PositiveInfinity;
        public static float Abs(float f) { return Math.Abs(f); }
        public static int Abs(int i) { return Math.Abs(i); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static int Clamp(int v, int a, int b) { return v < a ? a : (v > b ? b : v); }
        public static float Clamp01(float v) { return Clamp(v, 0, 1); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float LerpUnclamped(float a, float b, float t) { return a + (b - a) * t; }
        public static float MoveTowards(float a, float b, float d) { return a < b ? Math.Min(a + d, b) : Math.Max(a - d, b); }
        public static float Sin(float f) { return (float)Math.Sin(f); }
        public static float Cos(float f) { return (float)Math.Cos(f); }
        public static float Sqrt(float f) { return (float)Math.Sqrt(f); }
        public static float Exp(float f) { return (float)Math.Exp(f); }
        public static float Pow(float f, float p) { return (float)Math.Pow(f, p); }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static int FloorToInt(float f) { return (int)Math.Floor(f); }
        public static int CeilToInt(float f) { return (int)Math.Ceiling(f); }
        public static int RoundToInt(float f) { return (int)Math.Round(f); }
        public static float Round(float f) { return (float)Math.Round(f); }
        public static float Sign(float f) { return f >= 0 ? 1 : -1; }
        public static bool Approximately(float a, float b) { return Abs(a - b) < 0.00001f; }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static float InverseLerp(float a, float b, float v) { return (v - a) / (b - a); }
        public static float DeltaAngle(float a, float b) { return ((b - a + 180) % 360) - 180; }
    }
    public static class Random
    {
        public static float Range(float min, float max) { return min; }
        public static int Range(int min, int max) { return min; }
        public static float value { get { return 0.5f; } }
        public static void InitState(int seed) {}
    }
    public static class Time
    {
        public static float deltaTime = 0.016f, fixedDeltaTime = 0.02f, unscaledDeltaTime = 0.016f;
        public static float time = 0f, unscaledTime = 0f, timeScale = 1f;
        public static int frameCount;
    }
    public static class Debug
    {
        public static void Log(object o) {}
        public static void LogWarning(object o) {}
        public static void LogError(object o) {}
        public static void DrawRay(Vector3 a, Vector3 b, Color c, float d = 0f) {}
        public static void DrawLine(Vector3 a, Vector3 b, Color c, float d = 0f) {}
    }
    public static class Application
    {
        public static RuntimePlatform platform = RuntimePlatform.WindowsPlayer;
        public static bool isMobile = false, isMobilePlatform = false, isFocused = true;
        public static string persistentDataPath = "", version = "1.0.0";
        public static int targetFrameRate;
        public static void Quit() {}
        public static void OpenURL(string url) {}
    }
    public static class Screen
    {
        public static int width = 1920, height = 1080;
        public static float dpi = 160f;
        public static Rect safeArea = new Rect(0, 0, 1920, 1080);
    }
    public static class PlayerPrefs { public static int GetInt(string k, int d) { return d; } public static float GetFloat(string k, float d) { return d; } public static void SetInt(string k, int v) {} public static void SetFloat(string k, float v) {} public static bool HasKey(string k) { return false; } }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public static class RenderSettings { public static bool fog; public static float fogDensity; }
    public static class QualitySettings
    {
        public static int currentLevel;
        public static int vSyncCount, pixelLightCount; public static float shadowDistance; public static ShadowResolution shadowResolution;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) {}
    }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object { return null; }
        public static T[] LoadAll<T>(string path) where T : Object { return new T[0]; }
        public static T GetBuiltinResource<T>(string path) where T : Object { return null; }
    }
    public static class Input
    {
        public static int touchCount;
        public static Touch[] touches = new Touch[0];
        public static bool GetKey(string k) { return false; }
        public static bool GetKeyDown(string k) { return false; }
        public static float GetAxis(string a) { return 0; }
        public static Vector3 acceleration = Vector3.zero;
    }
    public struct Touch
    {
        public int fingerId;
        public Vector2 position, deltaPosition;
        public TouchPhase phase;
    }
    public enum KeyCode { None, V, Escape, E, F, C, LeftShift, RightShift, R, W, A, S, D }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public static class GUIUtility { public static string systemCopyBuffer; }
    public static class Cursor { public static bool visible = true; public static void SetLockState(int s) {} }
    public class Camera : Behaviour
    {
        public static Camera main;
        public float fieldOfView, nearClipPlane, farClipPlane;
        public Vector3 ScreenToWorldPoint(Vector3 p) { return Vector3.zero; }
        public Ray ScreenPointToRay(Vector3 p) { return new Ray(Vector3.zero, Vector3.forward); }
        public void Render() {}
    }
    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour
    {
        public LightType type;
        public float intensity, range, spotAngle, bounceIntensity;
        public Color color;
        public LightShadows shadows;
        public bool castShadows;
    }
    public class AudioSource : Behaviour
    {
        public AudioClip clip;
        public float volume, pitch, spatialBlend, minDistance, maxDistance;
        public bool loop, playOnAwake, mute;
        public void Play() {}
        public void Play(AudioClip c) {}
        public void PlayOneShot(AudioClip c, float v = 1f) {}
        public void Pause() {}
        public void Stop() {}
    }
    public class AudioListener : Behaviour { public static float volume = 1f; }
    public class AudioClip : Object { public float length; public int samples; public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { return new AudioClip(); } public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream, AudioClip.PCMReaderCallback callback) { return new AudioClip(); } public bool SetData(float[] data, int dataOffset) { return true; } public bool GetData(float[] data, int dataOffset) { return true; } public delegate void PCMReaderCallback(float[] data); }
    public static class Microphone { public static string[] devices = new string[0]; public static AudioClip Start(string device, bool loop, int lengthSec, int frequency) { return new AudioClip(); } public static void End(string device) {} public static int GetPosition(string device) { return 0; } public static bool IsRecording(string device) { return false; } }
    public class ParticleSystem : Behaviour
    {
        public void Play() {}
        public void Stop() {}
    }
    public class Renderer : Component
    {
        public bool enabled;
        public Material material;
        public Material[] materials;
        public Bounds bounds;
    }
    public class MeshRenderer : Renderer { public bool castShadows, receiveShadows; }
    public class SkinnedMeshRenderer : Renderer { public Transform[] bones; }
    public class Material : Object
    {
        public Material(Shader s) {}
        public Color color;
        public void SetFloat(string name, float v) {}
        public void SetColor(string name, Color c) {}
        public void SetInt(string name, int v) {}
        public void EnableKeyword(string keyword) {}
        public void SetOverrideTag(string tag, string val) {}
        public int renderQueue;
    }
    public class Animator : Behaviour
    {
        public float speed;
        public void SetInteger(string n, int v) {}
        public void SetBool(string n, bool v) {}
        public void SetFloat(string n, float v) {}
        public void SetTrigger(string n) {}
        public void Play(string n) {}
    }
    public class Collider : Component
    {
        public bool enabled, isTrigger;
        public Bounds bounds;
    }
    public class BoxCollider : Collider { public Vector3 center, size; }
    public class SphereCollider : Collider { public Vector3 center; public float radius; }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius, height; }
    public class Rigidbody : Component
    {
        public float mass;
        public bool useGravity, isKinematic;
        public Vector3 velocity;
        public void AddForce(Vector3 f, ForceMode m = ForceMode.Force) {}
    }
    public class CharacterController : Collider
    {
        public float height, radius, stepOffset, slopeLimit, speed;
        public bool isGrounded;
        public Vector3 velocity;
        public CollisionFlags Move(Vector3 motion) { return CollisionFlags.None; }
    }
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public static class Physics
    {
        public static bool Raycast(Vector3 origin, Vector3 dir, out RaycastHit hit, float maxDist, int layerMask = -1) { hit = new RaycastHit(); return false; }
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDist, int layerMask = -1) { hit = new RaycastHit(); return false; }
        public static bool SphereCast(Vector3 origin, float radius, Vector3 dir, out RaycastHit hit, float maxDist, int layerMask = -1) { hit = new RaycastHit(); return false; }
        public static Collider[] OverlapSphere(Vector3 pos, float radius, int layerMask = -1) { return new Collider[0]; }
    }
}

namespace UnityEngine.AI
{
    public class NavMeshPath { public Vector3[] corners = new Vector3[0]; public int status; }
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public class NavMeshAgent : Behaviour
    {
        public float speed, angularSpeed, acceleration, stoppingDistance, radius, height; public int areaMask = -1;
        public bool autoBraking, isStopped;
        public Vector3 destination;
        public Vector3 velocity;
        public Vector3 nextPosition;
        public NavMeshPath path;
        public void SetDestination(Vector3 target) {}
        public bool SetPath(NavMeshPath p) { return true; }
        public void CalculatePath(Vector3 target, NavMeshPath p) {}
        public bool Warp(Vector3 pos) { return true; }
        public void ResetPath() {}
        public bool pathPending;
        public bool hasPath { get { return false; } }
        public float remainingDistance;
        public ObstacleAvoidanceType obstacleAvoidanceType;
    }
    public enum ObstacleAvoidanceType { NoObstacleAvoidance, LowQualityObstacleAvoidance, GoodQualityObstacleAvoidance, HighQualityObstacleAvoidance }
    public static class NavMesh
    {
        public static bool SamplePosition(Vector3 source, out Vector3 dest, float maxDist, int areaMask) { dest = source; return true; }
        public static bool CalculatePath(Vector3 a, Vector3 b, int areaMask, NavMeshPath path) { return true; }
    }
}

namespace Unity.AI.Navigation
{
    using UnityEngine;
    public enum CollectObjects { All, Children, Volume }
    public class NavMeshBuildSettings { public float agentRadius, agentHeight; }
    public class NavMeshSurface : Behaviour
    {
        public CollectObjects collectObjects;
        public int agentTypeID;
        public NavMeshBuildSettings buildSettings;
        public void BuildNavMesh() {}
        public void AddData() {}
    }
}

namespace UnityEngine.UI
{
    public class Graphic : Behaviour { public Color color; public bool raycastTarget; }
    public class Image : Graphic { public Sprite sprite; public float fillAmount; public enum Type { Simple, Sliced, Filled } public Type type; }
    public class RawImage : Graphic { public Texture texture; }
    public class Text : Graphic { public string text; public Font font; public int fontSize; public bool supportRichText; public TextAnchor alignment; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public class Font : Object {}
    public class Button : Behaviour
    {
        public bool interactable; public Graphic targetGraphic;
        public UnityEngine.Events.UnityEvent onClick = new UnityEngine.Events.UnityEvent();
    }
    public class Slider : Behaviour
    {
        public float minValue, maxValue, value;
        public bool interactable, wholeNumbers;
        public UnityEngine.Events.UnityEvent<float> onValueChanged = new UnityEngine.Events.UnityEvent<float>();
    }
    public class InputField : Behaviour { public string text; public UnityEngine.UI.Text textComponent; public int characterLimit; public UnityEngine.Events.UnityEvent<string> onValueChanged = new UnityEngine.Events.UnityEvent<string>(); }
    public class Toggle : Behaviour
    {
        public bool isOn;
        public UnityEngine.Events.UnityEvent<bool> onValueChanged = new UnityEngine.Events.UnityEvent<bool>();
    }
    public class Canvas : Behaviour { public int sortingOrder; public RenderMode renderMode; }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight; }
    public class GraphicRaycaster : Behaviour {}
    public class RectMask2D : Behaviour {}
    public static class RectTransformUtility { public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) { localPoint = screenPoint; return true; } }
}
namespace UnityEngine.Events
{
    public class UnityEvent { public void AddListener(Action a) {} public void RemoveListener(Action a) {} public void Invoke() {} }
    public class UnityEvent<T> { public void AddListener(Action<T> a) {} public void RemoveListener(Action<T> a) {} public void Invoke(T t) {} }
}
namespace UnityEngine.EventSystems
{
    public class EventSystem : Behaviour {}
    public class EventTrigger : Behaviour {}
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData data); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData data); }
    public interface IBeginDragHandler { void OnBeginDrag(PointerEventData data); }
    public interface IDragHandler { void OnDrag(PointerEventData data); }
    public interface IEndDragHandler { void OnEndDrag(PointerEventData data); }
    public class PointerEventData { public Vector2 position, delta; public int pointerId; }
}
namespace TMPro
{
    public class TextMeshProUGUI : UnityEngine.UI.Graphic
    {
        public string text;
        public float fontSize;
        public bool enableWordWrapping;
        public UnityEngine.UI.TextAnchor alignment;
        public void SetText(string s) { text = s; }
    }
}
namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name; public int buildIndex; }
    public static class SceneManager
    {
        public static Scene GetActiveScene() { return new Scene(); }
        public static void LoadScene(string name) {}
        public static void LoadScene(int index) {}
        public static void LoadSceneAsync(string name) {}
    }
}

namespace Unity.Netcode
{
    using UnityEngine;
    using Unity.Collections;
    [AttributeUsage(AttributeTargets.Method)] public class ServerRpcAttribute : Attribute
    {
        public RpcDelivery Delivery;
        public bool RequireOwnership = true;
    }
    [AttributeUsage(AttributeTargets.Method)] public class ClientRpcAttribute : Attribute
    {
        public RpcDelivery Delivery;
        public ClientRpcSendParams ClientRpcSendParams;
    }
    public enum RpcDelivery { Reliable, Unreliable }
    public struct ServerRpcParams { public struct ReceiveParams { public ulong SenderClientId; } public ReceiveParams Receive; }
    public struct ClientRpcParams { public ClientRpcSendParams Send; }
    public struct ClientRpcSendParams { public ulong[] TargetClientIds; }
    public class NetworkVariable<T>
    {
        public T Value;
        public delegate void OnValueChangedDelegate(T previous, T next);
        public event OnValueChangedDelegate OnValueChanged;
        public NetworkVariable(T initial) { Value = initial; }
        public NetworkVariable(T initial, NetworkVariableReadPermission read, NetworkVariableWritePermission write) { Value = initial; }
        public bool IsDirty() { return false; }
    }
    public enum NetworkVariableReadPermission { Everyone, Owner }
    public enum NetworkVariableWritePermission { Server, Owner }
    public class NetworkObject : MonoBehaviour
    {
        public bool DestroyWithScene;
        public ulong NetworkObjectId;
        public ulong OwnerClientId;
        public bool IsOwner, IsServer, IsLocalPlayer, IsSpawned;
        public bool IsHost { get { return IsServer; } }
        public void Spawn(bool destroyWithScene = false) {}
        public void Despawn() {}
        public bool TryGetComponent<T>(out T c) where T : Component { c = null; return false; }
    }
    public class NetworkBehaviour : MonoBehaviour
    {
        public NetworkObject NetworkObject;
        public bool IsServer, IsClient, IsHost, IsOwner, IsLocalPlayer;
        public ulong OwnerClientId;
        public virtual void OnNetworkSpawn() {}
        public virtual void OnNetworkDespawn() {}
    }
    public class NetworkManager : MonoBehaviour
    {
        public static NetworkManager Singleton;
        public int MaxConnections;
        public ulong LocalClientId;
        public bool IsServer, IsHost, IsListening;
        public Dictionary<ulong, NetworkClient> ConnectedClients = new Dictionary<ulong, NetworkClient>();
        public NetworkClient LocalClient;
        public NetworkConfig NetworkConfig = new NetworkConfig();
        public event Action OnServerStarted;
        public event Action OnClientStarted;
        public event Action<ulong> OnClientConnectedCallback;
        public event Action<ulong> OnClientDisconnectCallback;
        public void StartHost() {}
        public void StartClient() {}
        public void StartServer() {}
        public void Shutdown() {}
        public void AddNetworkPrefab(UnityEngine.GameObject prefab) {}
        public bool RemoveNetworkPrefab(UnityEngine.GameObject prefab) { return true; }
        public bool StartRelayHost(uint allocatedRelayCapacity = 4) { return true; }
        public bool StartRelayClient(string joinCode) { return true; }
        public void SetRelayServerData(string ipv4Address, ushort port, byte[] allocationIdBytes, byte[] keyBytes, byte[] connectionDataBytes, byte[] hostConnectionDataBytes = null, bool isSecure = false) {}
    }
    public class NetworkConfig { public UnityEngine.GameObject PlayerPrefab; public bool EnableNetworkLogs; }
    public class NetworkClient
    {
        public ulong ClientId;
        public NetworkObject PlayerObject;
    }
    public class NetworkTransform : NetworkBehaviour
    {
        public enum AuthorityModes { Server = 0, Owner = 1 }
        public AuthorityModes AuthorityMode;
        public bool SyncPositionX, SyncPositionY, SyncPositionZ, SyncRotAngleX, SyncRotAngleY, SyncRotAngleZ, SyncScaleX, SyncScaleY, SyncScaleZ;
    }
}

namespace Unity.Services.Core
{
    public static class UnityServices { public static Task InitializeAsync() { return null; } }
}
namespace Unity.Services.Authentication
{
    public static class AuthenticationService
    {
        public static IAuthenticationService Instance;
    }
    public interface IAuthenticationService
    {
        string PlayerId { get; }
        bool IsSignedIn { get; }
        Task SignInAnonymouslyAsync();
    }
}
namespace Unity.Services.Lobbies.Models
{
    public enum DataObjectVisibilityOptions { Public = 0, Private = 1, Member = 2 }
    public class DataObject
    {
        public string Value;
        public DataObjectVisibilityOptions Visibility;
        public DataObject() {}
        public DataObject(DataObjectVisibilityOptions visibility, string value) { Visibility = visibility; Value = value; }
    }
    public class Lobby
    {
        public string Id;
        public string LobbyCode;
        public string Name;
        public int MaxPlayers;
        public int AvailableSlots;
        public bool IsPrivate;
        public Dictionary<string, DataObject> Data = new Dictionary<string, DataObject>();
    }
    public class QueryResponse { public List<Lobby> Results = new List<Lobby>(); }
}
namespace Unity.Services.Lobbies
{
    using Unity.Services.Lobbies.Models;
    public class CreateLobbyOptions { public bool IsPrivate; public Dictionary<string, DataObject> Data; }
    public class JoinLobbyByCodeOptions {}
    public class UpdateLobbyOptions { public Dictionary<string, DataObject> Data; }
    public class QueryLobbiesOptions { public int Count; public List<QueryFilter> Filters = new List<QueryFilter>(); }
    public class QueryFilter
    {
        public static QueryFilter StringEquals(string field, string value) { return new QueryFilter(); }
    }
    public interface ILobbyService
    {
        Task<Lobby> CreateLobbyAsync(string name, int maxPlayers, CreateLobbyOptions options = null);
        Task<Lobby> JoinLobbyByCodeAsync(string lobbyCode, JoinLobbyByCodeOptions options = null);
        Task<QueryResponse> QueryLobbiesAsync(QueryLobbiesOptions options = null);
        Task DeleteLobbyAsync(string lobbyId);
        Task RemovePlayerAsync(string lobbyId, string playerId);
        Task SendHeartbeatPingAsync(string lobbyId);
    }
    public static class LobbyService { public static ILobbyService Instance; }
}
namespace Unity.Services.Relay.Models
{
    public class RelayServerEndpoint
    {
        public string ConnectionType;
        public string Host;
        public int Port;
        public bool Secure;
    }
    public class RelayServer { public string IpV4; public int Port; }
    public class Allocation
    {
        public Guid AllocationId;
        public byte[] AllocationIdBytes, ConnectionData, Key;
        public List<RelayServerEndpoint> ServerEndpoints = new List<RelayServerEndpoint>();
        public RelayServer RelayServer;
    }
    public class JoinAllocation : Allocation { public byte[] HostConnectionData; }
}
namespace Unity.Services.Relay
{
    using Unity.Services.Relay.Models;
    public interface IRelayService
    {
        Task<Allocation> CreateAllocationAsync(int maxConnections, string region = null);
        Task<string> GetJoinCodeAsync(Guid allocationId);
        Task<JoinAllocation> JoinAllocationAsync(string joinCode);
    }
    public static class RelayService { public static IRelayService Instance; }
}

namespace Unity.Collections
{
    public struct FixedString32Bytes
    {
        public string Value;
        public FixedString32Bytes(string s) { Value = s; }
        public override string ToString() { return Value ?? ""; }
        public static implicit operator FixedString32Bytes(string s) { return new FixedString32Bytes(s); }
    }
    public struct FixedString64Bytes
    {
        public string Value;
        public FixedString64Bytes(string s) { Value = s; }
        public override string ToString() { return Value ?? ""; }
        public static implicit operator FixedString64Bytes(string s) { return new FixedString64Bytes(s); }
    }
    public struct FixedString128Bytes
    {
        public string Value;
        public FixedString128Bytes(string s) { Value = s; }
        public override string ToString() { return Value ?? ""; }
        public static implicit operator FixedString128Bytes(string s) { return new FixedString128Bytes(s); }
    }
}
namespace Unity.Netcode
{
    public interface IReaderWriter {}
    public struct ReaderWriter : IReaderWriter {}
    public struct BufferSerializer<T> where T : IReaderWriter
    {
        public bool IsReader;
        public void SerializeValue(ref byte v) {}
        public void SerializeValue(ref bool v) {}
        public void SerializeValue(ref int v) {}
        public void SerializeValue(ref uint v) {}
        public void SerializeValue(ref ulong v) {}
        public void SerializeValue(ref float v) {}
        public void SerializeValue(ref Unity.Collections.FixedString32Bytes v) {}
        public void SerializeValue(ref Unity.Collections.FixedString64Bytes v) {}
        public void SerializeValue(ref Unity.Collections.FixedString128Bytes v) {}
    }
    public interface INetworkSerializable
    {
        void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter;
    }
}
namespace Unity.Netcode.Transports.UTP
{
    public struct ConnectionData
    {
        public string IPv4Address;
        public ushort Port;
        public void SetConnectionData(string ipv4, ushort port) { IPv4Address = ipv4; Port = port; }
    }
    public class UnityTransport : UnityEngine.MonoBehaviour
    {
        public ConnectionData ConnectionData;
        public void SetConnectionData(string ipv4, ushort port) { ConnectionData.IPv4Address = ipv4; ConnectionData.Port = port; }
        public void SetRelayServerData(string ipv4Address, ushort port, byte[] allocationIdBytes, byte[] keyBytes, byte[] connectionDataBytes, byte[] hostConnectionDataBytes = null, bool isSecure = false) {}
    }
}
namespace UnityEngine
{
    public class Mesh : Object {}
    public class MeshFilter : Component { public Mesh mesh; public Mesh sharedMesh; }
    public class MeshCollider : Collider { public Mesh sharedMesh; public bool convex; }
}