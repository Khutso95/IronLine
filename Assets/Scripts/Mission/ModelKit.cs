using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace IronLine
{
    /// <summary>
    /// Places the CC0 Kenney models (kenney.nl) and plays the character clips.
    /// </summary>
    public static class ModelKit
    {
        static readonly Dictionary<string, AnimationClip> Clips = new Dictionary<string, AnimationClip>();
        static Material lit;

        public static bool AttachPerson(Transform actor, string skinName, float height)
        {
            GameObject body = Spawn("soldier", skinName, height, actor, Vector3.zero, Quaternion.identity, solid: false);
            if (body == null)
                return false;

            AlignFeet(body, actor.position.y);
            Arm(actor);
            PersonVisual visual = actor.gameObject.AddComponent<PersonVisual>();
            visual.Bind(body);
            return true;
        }

        public static GameObject Spawn(string modelName, string textureName, float height, Transform parent, Vector3 localPosition, Quaternion localRotation, bool solid)
        {
            GameObject prefab = Resources.Load<GameObject>("Art/" + modelName);
            Texture2D texture = Resources.Load<Texture2D>("Art/" + textureName);
            if (prefab == null)
                return null;

            var go = Object.Instantiate(prefab, parent);
            go.name = modelName;
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = Vector3.one;
            Paint(go, texture);
            FitHeight(go, height);
            if (solid)
                AddBox(go);
            else
                StripColliders(go);
            return go;
        }

        public static void Arm(Transform actor)
        {
            var gun = new GameObject("Rifle");
            gun.transform.SetParent(actor, false);
            gun.transform.localPosition = new Vector3(0.16f, 1.15f, 0.28f);
            gun.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(gun.transform, false);
            part.transform.localScale = new Vector3(0.06f, 0.08f, 0.55f);
            Object.Destroy(part.GetComponent<Collider>());
        }

        public static void AlignFeet(GameObject go, float groundY)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            go.transform.position += Vector3.up * (groundY - bounds.min.y);
        }

        public static void PlaceWorld(string modelName, string textureName, float height, Vector3 position, Quaternion rotation, Transform parent, bool solid)
        {
            GameObject go = Spawn(modelName, textureName, height, parent, Vector3.zero, Quaternion.identity, solid);
            if (go == null)
                return;

            go.transform.SetPositionAndRotation(position, rotation);
            SitOnGround(go, position.y);
        }

        static void Paint(GameObject go, Texture2D texture)
        {
            Material source = Lit();
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
            {
                var material = new Material(source);
                if (texture != null)
                {
                    if (material.HasProperty("_BaseMap"))
                        material.SetTexture("_BaseMap", texture);
                    if (material.HasProperty("_MainTex"))
                        material.SetTexture("_MainTex", texture);
                }
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        static Material Lit()
        {
            if (lit != null)
                return lit;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            lit = new Material(shader);
            if (lit.HasProperty("_BaseColor"))
                lit.SetColor("_BaseColor", Color.white);
            if (lit.HasProperty("_Smoothness"))
                lit.SetFloat("_Smoothness", 0.15f);
            lit.color = Color.white;
            return lit;
        }

        static void FitHeight(GameObject go, float height)
        {
            Bounds bounds = BoundsOf(go);
            if (bounds.size.y < 0.001f)
                return;

            float scale = height / bounds.size.y;
            go.transform.localScale = Vector3.one * scale;
        }

        static void SitOnGround(GameObject go, float groundY)
        {
            Bounds bounds = BoundsOf(go);
            float lift = groundY - bounds.min.y;
            go.transform.position += Vector3.up * lift;
        }

        static void AddBox(GameObject go)
        {
            StripColliders(go);
            Bounds bounds = BoundsOf(go);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(bounds.center);
            Vector3 lossy = go.transform.lossyScale;
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.001f, lossy.x),
                bounds.size.y / Mathf.Max(0.001f, lossy.y),
                bounds.size.z / Mathf.Max(0.001f, lossy.z));
        }

        static void StripColliders(GameObject go)
        {
            foreach (Collider collider in go.GetComponentsInChildren<Collider>())
                Object.Destroy(collider);
        }

        static Bounds BoundsOf(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        public static AnimationClip Clip(string name)
        {
            if (Clips.TryGetValue(name, out AnimationClip cached))
                return cached;

            Object[] assets = Resources.LoadAll("Art/" + name);
            AnimationClip best = null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && clip.length > 0.05f && !clip.name.StartsWith("__preview"))
                {
                    best = clip;
                    break;
                }
            }

            Clips[name] = best;
            return best;
        }
    }

    public class PersonVisual : MonoBehaviour
    {
        GameObject body;
        Animator animator;
        PlayableGraph graph;
        AnimationPlayableOutput output;
        AnimationClipPlayable playable;
        bool ready;
        string current = "";

        public void Bind(GameObject visual)
        {
            body = visual;
        }

        public void SetMove(float speed, bool crouching, bool fighting, bool dead)
        {
            string next = "idle";
            if (dead)
                next = "death";
            else if (crouching)
                next = "crouch";
            else if (fighting && speed < 0.4f)
                next = "shoot";
            else if (speed > 5.2f)
                next = "run";
            else if (speed > 0.35f)
                next = "walk";
            Play(next);
        }

        void Play(string name)
        {
            if (current == name)
                return;

            AnimationClip clip = ModelKit.Clip(name);
            if (clip == null)
                return;

            if (animator == null)
            {
                animator = body != null ? body.GetComponentInChildren<Animator>() : GetComponentInChildren<Animator>();
                if (animator == null && body != null)
                    animator = body.AddComponent<Animator>();
            }

            if (animator == null)
                return;

            if (!ready)
            {
                graph = PlayableGraph.Create("IronLinePerson");
                graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                output = AnimationPlayableOutput.Create(graph, "Body", animator);
                ready = true;
            }

            if (playable.IsValid())
                playable.Destroy();

            playable = AnimationClipPlayable.Create(graph, clip);
            output.SetSourcePlayable(playable);
            if (!graph.IsPlaying())
                graph.Play();
            current = name;
        }

        void OnDestroy()
        {
            if (ready && graph.IsValid())
                graph.Destroy();
        }
    }
}
