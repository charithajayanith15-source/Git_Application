using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GitAR
{
    /// <summary>Builds and animates the five low-poly Git exhibits used by the mobile lesson.</summary>
    public sealed class GitARExhibit : MonoBehaviour
    {
        static readonly Color Navy = new Color(.035f, .08f, .16f);
        static readonly Color Blue = new Color(.10f, .48f, .93f);
        static readonly Color Mint = new Color(.10f, .77f, .59f);
        static readonly Color Coral = new Color(.96f, .27f, .30f);
        static readonly Color Gold = new Color(1f, .68f, .13f);
        static readonly Color Paper = new Color(.88f, .94f, 1f);
        static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();
        readonly List<GameObject> pieces = new List<GameObject>();
        readonly List<Transform> labels = new List<Transform>();
        Coroutine animation;
        Camera viewer;
        int lesson, step;
        bool alternate;

        public void Build(int lessonIndex, int lessonStep)
        {
            if (lessonIndex != lesson) alternate = false;
            lesson = lessonIndex;
            step = lessonStep;
            StopAllCoroutines();
            animation = null;
            foreach (var piece in pieces) if (piece) Destroy(piece);
            pieces.Clear();
            labels.Clear();
            BuildPlatform();
            switch (lesson)
            {
                case 0: BuildWorkingTree(); break;
                case 1: BuildHistory(); break;
                case 2: BuildBranches(); break;
                case 3: BuildMerge(); break;
                default: BuildRemote(); break;
            }
            Label("MODULE " + (lesson + 1), new Vector3(0, 1.18f, -.02f), .055f, Mint);
            animation = StartCoroutine(AnimateLesson());
        }

        void LateUpdate()
        {
            if (!viewer) viewer = Camera.main;
            if (!viewer) return;
            foreach (var label in labels)
            {
                if (!label) continue;
                Vector3 direction = viewer.transform.position - label.position;
                direction = Vector3.ProjectOnPlane(direction, Vector3.up);
                // TextMesh glyphs face the object's local -Z side. Point that face at the viewer.
                if (direction.sqrMagnitude > .0001f) label.rotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
            }
        }

        public void ToggleLayer()
        {
            alternate = !alternate;
            Build(lesson, step);
        }

        public void ResolveConflict(bool keepIncoming)
        {
            alternate = keepIncoming;
            Build(lesson, step);
        }

        void BuildPlatform()
        {
            Cylinder("Floating exhibit base", new Vector3(0,.04f,0), new Vector3(1.22f, .075f, .72f), Navy);
            Box("Inlaid top surface", new Vector3(0, .065f, 0), new Vector3(2.28f, .045f, 1.27f), new Color(.08f, .15f, .25f));
            Box("Front status strip", new Vector3(0, .10f, .647f), new Vector3(1.55f, .026f, .018f), Mint);
            for (int i = 0; i < 4; i++)
                Sphere("Status light", new Vector3(-.54f + i * .36f, .12f, .61f), Vector3.one * .055f, i == 3 ? Gold : Blue);
        }

        void BuildWorkingTree()
        {
            string[] names = { "WORKING TREE", "STAGING AREA", "REPOSITORY" };
            Color[] colors = { Blue, Mint, new Color(.34f, .49f, .70f) };
            for (int i = 0; i < 3; i++)
            {
                float x = -.73f + i * .73f;
                Box(names[i], new Vector3(x, .20f, 0), new Vector3(.64f, .16f, .68f), colors[i]);
                Label(names[i], new Vector3(x, .305f, .33f), .075f, Paper);
                for (int row = 0; row < 3; row++)
                    Box("File row", new Vector3(x, .31f + row * .028f, -.13f + row * .14f), new Vector3(.38f, .018f, .035f), row == 0 ? Gold : Paper);
            }
            Vector3[] stops = { new Vector3(-.73f,.58f,0), new Vector3(0,.58f,0), new Vector3(.73f,.58f,0) };
            Box("README file card", stops[Mathf.Clamp(step, 0, 2)], new Vector3(.33f, .39f, .07f), step == 2 ? Gold : Paper);
            Label("README.md", stops[Mathf.Clamp(step, 0, 2)] + new Vector3(0,.02f,-.045f), .075f, Navy);
            Label(step == 0 ? "EDIT" : step == 1 ? "STAGED" : "COMMITTED", stops[Mathf.Clamp(step, 0, 2)] + Vector3.up * .23f, .09f, Mint);
            FlowArrow(new Vector3(-.35f,.50f,0), new Vector3(-.15f,.50f,0), Gold);
            FlowArrow(new Vector3(.38f,.50f,0), new Vector3(.57f,.50f,0), Gold);
        }

        void BuildHistory()
        {
            Vector3[] points = new Vector3[5];
            for (int i = 0; i < 5; i++) points[i] = new Vector3(-.90f + i * .45f, .56f, 0);
            for (int i = 0; i < 4; i++) Rail(points[i], points[i + 1], Mint, .055f);
            for (int i = 0; i < 5; i++) CommitNode("C" + (i + 1), points[i], i == Mathf.Clamp(step + 1, 0, 4) ? Gold : Blue);
            Label("HEAD", points[Mathf.Clamp(step + 1, 0, 4)] + Vector3.up * .25f, .11f, Mint);
            Box("Snapshot comparison", new Vector3(0,.23f,.38f), new Vector3(1.25f,.12f,.30f), alternate ? Coral : Navy);
            Label(alternate ? "CHANGES: +3  -1" : "PARENT SNAPSHOTS", new Vector3(0,.31f,.39f), .075f, Paper);
        }

        void BuildBranches()
        {
            Vector3 root = new Vector3(-.86f,.51f,0), fork = new Vector3(-.18f,.51f,0);
            Vector3 mainA = new Vector3(.38f,.76f,0), mainB = new Vector3(.92f,.76f,0);
            Vector3 featA = new Vector3(.38f,.27f,0), featB = new Vector3(.92f,.27f,0);
            Rail(root,fork,Blue,.055f); Rail(fork,mainA,Mint,.055f); Rail(mainA,mainB,Mint,.055f);
            Rail(fork,featA,Coral,.055f); Rail(featA,featB,Coral,.055f);
            CommitNode("A1",root,Blue); CommitNode("A2",fork,Blue);
            CommitNode("main",mainA,Mint); CommitNode("feature",featA,Coral);
            if (step >= 2) CommitNode("F1",featB,Gold);
            Label("HEAD → " + (step >= 1 ? "feature" : "main"), new Vector3(.12f,1.02f,.20f), .095f, Paper);
            if (step >= 1) Pointer("HEAD", step >= 2 ? featB : featA, Coral);
            else Pointer("HEAD", mainA, Mint);
        }

        void BuildMerge()
        {
            Vector3[] main = { new Vector3(-.88f,.78f,0), new Vector3(-.38f,.78f,0), new Vector3(.08f,.78f,0) };
            Vector3[] feature = { new Vector3(-.88f,.24f,0), new Vector3(-.38f,.24f,0), new Vector3(.08f,.24f,0) };
            Rail(main[0],main[1],Mint,.055f); Rail(main[1],main[2],Mint,.055f);
            Rail(feature[0],feature[1],Coral,.055f); Rail(feature[1],feature[2],Coral,.055f);
            CommitNode("main",main[1],Mint); CommitNode("feature",feature[1],Coral);
            CommitNode("M",new Vector3(.60f,.51f,0),step >= 2 ? Gold : Blue);
            Rail(main[2],new Vector3(.48f,.60f,0),Mint,.05f); Rail(feature[2],new Vector3(.48f,.42f,0),Coral,.05f);
            Box(alternate ? "RESOLVED" : "CONFLICT", new Vector3(0,.23f,.42f), new Vector3(1.08f,.20f,.20f), alternate ? Mint : Coral);
            Label(alternate ? "final file staged" : "<<<<<<<  =======  >>>>>>>", new Vector3(0,.34f,.43f), .065f, Paper);
            if (step >= 1 && !alternate)
            {
                Box("Current version", new Vector3(-.43f,.53f,.36f), new Vector3(.58f,.26f,.10f), Blue);
                Box("Incoming version", new Vector3(.43f,.53f,.36f), new Vector3(.58f,.26f,.10f), Coral);
            }
        }

        void BuildRemote()
        {
            Box("LOCAL REPOSITORY", new Vector3(-.62f,.32f,0), new Vector3(.84f,.38f,.74f), Blue);
            Label("your machine", new Vector3(-.62f,.53f,.39f), .075f, Paper);
            Box("REMOTE REPO", new Vector3(.66f,.32f,0), new Vector3(.82f,.38f,.74f), Mint);
            // Three overlapping spheres and a base make a recognizable repository cloud.
            Sphere("Remote cloud", new Vector3(.66f,.69f,0), new Vector3(.62f,.42f,.38f), Mint);
            Sphere("Cloud lobe", new Vector3(.42f,.68f,.01f), new Vector3(.38f,.34f,.34f), Mint);
            Sphere("Cloud lobe", new Vector3(.88f,.68f,.01f), new Vector3(.38f,.34f,.34f), Mint);
            for (int i = 0; i < 3; i++) CommitNode("C" + (i + 1), new Vector3(-.86f + i * .23f,.58f,-.13f), i <= step ? Gold : Paper);
            Rail(new Vector3(-.08f,.60f,0),new Vector3(.17f,.60f,0),Gold,.045f);
            if (step >= 1) Packet("Push packet", new Vector3(.15f,.62f,0), Gold);
            Box("PULL REQUEST  ·  REVIEW", new Vector3(0,.20f,.43f), new Vector3(1.14f,.18f,.12f), alternate ? Mint : Coral);
            Label(step >= 2 ? "APPROVED  ·  MERGED" : "Open review", new Vector3(0,.30f,.44f), .075f, Paper);
        }

        IEnumerator AnimateLesson()
        {
            var targets = new Vector3[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                targets[i] = pieces[i].transform.localScale;
                pieces[i].transform.localScale = Vector3.zero;
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                if (!pieces[i]) continue;
                Transform part = pieces[i].transform;
                if (!part) continue;
                Vector3 target = targets[i];
                float elapsed = 0;
                while (elapsed < .12f)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / .12f);
                    float eased = 1f - Mathf.Pow(1f - t, 3f);
                    part.localScale = target * eased;
                    yield return null;
                }
                part.localScale = target;
                if (i % 4 == 0) yield return new WaitForSeconds(.025f);
            }
            if (lesson == 0 || lesson == 1 || lesson == 4) yield return StartCoroutine(TravelCourier());
            else yield return StartCoroutine(PulseFocus());
        }

        IEnumerator TravelCourier()
        {
            Vector3 from;
            Vector3 to;
            if (lesson == 0) { from = new Vector3(-.73f,.58f,0); to = new Vector3(.73f,.58f,0); }
            else if (lesson == 1) { from = new Vector3(-.90f,.70f,0); to = new Vector3(-.90f + Mathf.Clamp(step + 1,1,4) * .45f,.70f,0); }
            else { from = new Vector3(-.70f,.62f,0); to = new Vector3(.70f,.62f,0); }
            var courier = Sphere("Animated Git object", from, Vector3.one * (lesson == 1 ? .15f : .105f), Gold);
            float elapsed = 0;
            while (elapsed < .9f)
            {
                    if (!courier) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed / .9f));
                courier.transform.localPosition = Vector3.Lerp(from,to,t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .28f);
                yield return null;
            }
            if (!courier) yield break;
            courier.transform.localPosition = to;
        }

        IEnumerator PulseFocus()
        {
            Transform focus = null;
            string expected = lesson == 1 ? "Commit C" + (Mathf.Clamp(step + 1,1,5)) : lesson == 2 ? (step >= 2 ? "Commit F1" : "Commit " + (step >= 1 ? "feature" : "main")) : "Commit M";
            foreach (var part in pieces) if (part && part.name == expected) { focus = part.transform; break; }
            if (!focus) yield break;
            Vector3 original = focus.localScale;
            float elapsed = 0;
            while (elapsed < 1.2f)
            {
                if (!focus) yield break;
                elapsed += Time.deltaTime;
                float pulse = 1f + .16f * Mathf.Sin(elapsed * 7f);
                focus.localScale = original * pulse;
                yield return null;
            }
            focus.localScale = original;
        }

        GameObject Box(string name, Vector3 position, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(transform, false); go.transform.localPosition = position; go.transform.localScale = size;
            Paint(go, color); pieces.Add(go); return go;
        }
        GameObject Cylinder(string name, Vector3 position, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(transform, false); go.transform.localPosition = position; go.transform.localScale = size;
            Paint(go, color); pieces.Add(go); return go;
        }
        GameObject Sphere(string name, Vector3 position, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.transform.SetParent(transform, false); go.transform.localPosition = position; go.transform.localScale = size;
            Paint(go, color); pieces.Add(go); return go;
        }
        void CommitNode(string name, Vector3 position, Color color)
        {
            Cylinder("Commit ring", position, new Vector3(.29f,.055f,.29f), Paper);
            Sphere("Commit " + name, position + Vector3.up * .095f, Vector3.one * .23f, color);
            Label(name, position + Vector3.up * .24f, .095f, Paper);
        }
        void Pointer(string label, Vector3 position, Color color)
        {
            Box(label + " pointer", position + Vector3.up * .40f, new Vector3(.24f,.10f,.12f), color);
            Label(label, position + Vector3.up * .48f, .075f, Paper);
        }
        void Packet(string label, Vector3 position, Color color) => Sphere(label, position, Vector3.one * .14f, color);
        void FlowArrow(Vector3 from, Vector3 to, Color color)
        {
            Rail(from,to,color,.035f);
            var tip = Box("Flow arrowhead", to + Vector3.right * .05f, new Vector3(.11f,.07f,.08f), color);
            tip.transform.localRotation = Quaternion.Euler(0,0,-35f);
        }
        void Rail(Vector3 from, Vector3 to, Color color, float thickness)
        {
            Vector3 delta = to - from;
            var rail = Cylinder("Branch rail / parent link", (from + to) * .5f, new Vector3(thickness,delta.magnitude * .5f,thickness), color);
            rail.transform.localRotation = Quaternion.FromToRotation(Vector3.up,delta);
        }
        void Label(string value, Vector3 position, float size, Color color)
        {
            var go = new GameObject("3D label · " + value);
            go.transform.SetParent(transform,false); go.transform.localPosition=position;
            var text=go.AddComponent<TextMesh>(); text.text=value; text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=38; text.characterSize=Mathf.Clamp(size*.26f,.018f,.034f);
            text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=color; text.richText=false;
            labels.Add(go.transform);
            pieces.Add(go);
        }
        static void Paint(GameObject go, Color color)
        {
            int key=color.GetHashCode();
            if(!Materials.TryGetValue(key,out var material))
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")){color=color};
                Materials[key]=material;
            }
            go.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
}
