using UnityEngine;

namespace EchoPads
{
    public sealed class PadBoard : MonoBehaviour
    {
        internal const float Width = 2.1f;
        private static readonly Color[] Tints =
        {
            new Color32(91, 225, 255, 255),
            new Color32(193, 141, 255, 255),
            new Color32(255, 174, 104, 255),
            new Color32(198, 246, 125, 255)
        };
        private static readonly Color Fault = new Color32(255, 85, 113, 255);

        private readonly BoxCollider[] hitboxes = new BoxCollider[SequenceGame.PadCount];
        private readonly Transform[] caps = new Transform[SequenceGame.PadCount];
        private readonly Material[] capsMaterials = new Material[SequenceGame.PadCount];
        private readonly Material[] rimMaterials = new Material[SequenceGame.PadCount];
        private readonly Material[] markMaterials = new Material[SequenceGame.PadCount];
        private readonly float[] pulseUntil = new float[SequenceGame.PadCount];
        private readonly float[] energy = new float[SequenceGame.PadCount];
        private Mesh roundedPlate;
        private Material casing;
        private Material inset;
        private int faultPad = -1;

        internal static Color Tint(int pad) => Tints[pad];

        public void Initialize(Shader shader)
        {
            roundedPlate = CreatePlate();
            casing = new Material(shader) { color = new Color32(29, 38, 56, 255) };
            inset = new Material(shader) { color = new Color32(13, 19, 31, 255) };

            Plate("Chassis", transform, new Vector3(0, 0.065f, 0), new Vector3(Width, 0.13f, Width), casing);
            Plate("Recess", transform, new Vector3(0, 0.135f, 0), new Vector3(2.0f, 0.018f, 2.0f), inset);

            for (int i = 0; i < SequenceGame.PadCount; i++)
            {
                Vector3 position = new Vector3(i % 2 == 0 ? -0.49f : 0.49f, 0.21f, i < 2 ? 0.49f : -0.49f);
                var key = new GameObject("Pad " + (i + 1));
                key.transform.SetParent(transform, false);
                key.transform.localPosition = position;
                hitboxes[i] = key.AddComponent<BoxCollider>();
                hitboxes[i].size = new Vector3(0.93f, 0.18f, 0.93f);

                var cap = new GameObject("Moving cap").transform;
                cap.SetParent(key.transform, false);
                caps[i] = cap;
                rimMaterials[i] = new Material(shader);
                capsMaterials[i] = new Material(shader);
                markMaterials[i] = new Material(shader);
                Plate("Bezel", cap, Vector3.zero, new Vector3(0.91f, 0.13f, 0.91f), rimMaterials[i]);
                Plate("Face", cap, new Vector3(0, 0.071f, 0), new Vector3(0.85f, 0.028f, 0.85f), capsMaterials[i]);

                for (int mark = 0; mark <= i; mark++)
                {
                    float x = (mark - i * 0.5f) * 0.125f;
                    Plate("Index mark", cap, new Vector3(x, 0.091f, 0), new Vector3(0.07f, 0.009f, 0.07f), markMaterials[i]);
                }

                ApplyColors(i);
            }
        }

        public int Pick(Ray ray)
        {
            float nearest = float.PositiveInfinity;
            int selected = -1;
            for (int i = 0; i < hitboxes.Length; i++)
            {
                if (!hitboxes[i].Raycast(ray, out var hit, 50f) || hit.distance >= nearest)
                    continue;

                nearest = hit.distance;
                selected = i;
            }
            return selected;
        }

        public void Pulse(int pad, float duration)
        {
            energy[pad] = 1f;
            pulseUntil[pad] = Time.unscaledTime + duration;
            ApplyColors(pad);
        }

        public void ShowMistake(int pad)
        {
            faultPad = pad;
            ApplyColors(pad);
        }

        public void ResetFeedback()
        {
            faultPad = -1;
            for (int i = 0; i < hitboxes.Length; i++)
            {
                pulseUntil[i] = 0;
                energy[i] = 0;
                ApplyColors(i);
            }
        }

        private void Update()
        {
            for (int i = 0; i < caps.Length; i++)
            {
                float target = Time.unscaledTime < pulseUntil[i] ? 1f : 0f;
                energy[i] = Mathf.MoveTowards(energy[i], target, Time.unscaledDeltaTime * 8f);
                caps[i].localPosition = Vector3.down * (0.035f * energy[i]);
                ApplyColors(i);
            }
        }

        private void ApplyColors(int pad)
        {
            Color tint = faultPad == pad ? Fault : Tints[pad];
            float value = faultPad == pad ? 0.72f : energy[pad];
            capsMaterials[pad].color = Color.Lerp(Color.Lerp(inset.color, tint, 0.20f), tint, value);
            rimMaterials[pad].color = Color.Lerp(tint * 0.57f, Color.Lerp(tint, Color.white, 0.43f), value);
            markMaterials[pad].color = Color.Lerp(tint, inset.color, value);
        }

        private void Plate(string plateName, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var part = new GameObject(plateName, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = roundedPlate;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Mesh CreatePlate()
        {
            const int arc = 6;
            const int count = arc * 4;
            const float radius = 0.14f;
            var vertices = new Vector3[count * 2 + 1];
            var triangles = new int[count * 9];
            vertices[count * 2] = new Vector3(0, 0.5f, 0);

            for (int i = 0; i < count; i++)
            {
                int quadrant = i / arc;
                float angle = (quadrant * 90f + i % arc * 90f / (arc - 1)) * Mathf.Deg2Rad;
                float x = (quadrant is 0 or 3 ? 0.5f - radius : radius - 0.5f) + Mathf.Cos(angle) * radius;
                float z = (quadrant < 2 ? 0.5f - radius : radius - 0.5f) + Mathf.Sin(angle) * radius;
                vertices[i] = new Vector3(x, 0.5f, z);
                vertices[i + count] = new Vector3(x, -0.5f, z);

                int next = (i + 1) % count;
                int triangle = i * 9;
                triangles[triangle] = count * 2;
                triangles[triangle + 1] = next;
                triangles[triangle + 2] = i;
                triangles[triangle + 3] = i;
                triangles[triangle + 4] = next;
                triangles[triangle + 5] = next + count;
                triangles[triangle + 6] = i;
                triangles[triangle + 7] = next + count;
                triangles[triangle + 8] = i + count;
            }

            var mesh = new Mesh { name = "Rounded pad plate", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void OnDestroy()
        {
            foreach (var material in capsMaterials)
                Destroy(material);
            foreach (var material in rimMaterials)
                Destroy(material);
            foreach (var material in markMaterials)
                Destroy(material);
            Destroy(casing);
            Destroy(inset);
            Destroy(roundedPlate);
        }
    }
}
