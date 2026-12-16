using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>A little air pump that sits on the wall and points at the floor cell in front of it.</summary>
    public partial class PumpView : MonoBehaviour
    {
        Transform m_Body;
        Transform m_Plunger;
        Transform m_Tip;
        Mesh m_BodyMesh;

        // The little queue of spare blocks waiting behind the pump.
        const float SlotStart = 0.68f;
        const float SlotStep = 0.56f;
        Transform[] m_Supply;
        Transform m_Entering;
        Mesh m_SupplyMesh;
        float m_Feed;         // 1 right after a block was used, eases to 0

        bool m_Armed;
        float m_Press;        // 1 right after firing, eases back to 0
        float m_ArmedBlend;   // 0..1
        float m_Phase;

        public PumpData Data { get; private set; }

        /// <summary>One colour per link group (a, b, c, d), used for the collar and the hose between linked pumps.</summary>
        public static readonly Color[] LinkColors =
        {
            MaterialFactory.Hex(0x36D6E7), MaterialFactory.Hex(0xFF5FC8), MaterialFactory.Hex(0xFFD23E), MaterialFactory.Hex(0x8CE04A)
        };
        static Material[] s_LinkMaterials;

        /// <summary>Shared material for a link group (1 = a).</summary>
        public static Material LinkMaterial(int link)
        {
            if (s_LinkMaterials == null) s_LinkMaterials = new Material[LinkColors.Length];
            int i = Mathf.Max(0, link - 1) % LinkColors.Length;
            if (s_LinkMaterials[i] == null) s_LinkMaterials[i] = MaterialFactory.Toon(LinkColors[i], 0.45f, 0.2f);
            return s_LinkMaterials[i];
        }

        /// <summary>World position of the nozzle opening, for effects.</summary>
        public Vector3 NozzlePosition { get { return transform.TransformPoint(new Vector3(0f, 0.14f, 0.55f)); } }

        /// <summary>World direction the pump blows in.</summary>
        public Vector3 BlowDirection { get { return transform.forward; } }

        /// <summary>How far behind the pump its supply queue reaches (for camera framing).</summary>
        public static float SupplyReach(int count)
        {
            return count <= 0 ? 0.4f : SlotStart + SlotStep * (count - 1) + 0.3f;
        }

        /// <param name="plainColor">Colour a plain pump wears: the blob's own colour.</param>
        /// <param name="supplyCount">Spare blocks lined up behind the pump (0 = none).</param>
        public void Build(PumpData data, GameTheme theme, int plainColor, int supplyCount)
        {
            Data = data;
            transform.localPosition = BoardView.CellToLocal(data.cell) + Vector3.up * BoardView.WallHeight;
            transform.localRotation = Quaternion.LookRotation(new Vector3(data.dir.x, 0f, data.dir.y), Vector3.up);
            m_Phase = (data.cell.x * 0.37f + data.cell.y * 0.61f) % 1f * 6.28f;

            // Body
            var body = new GameObject("Body");
            m_Body = body.transform;
            m_Body.SetParent(transform, false);
            int bodyColor = data.color >= 0 ? data.color : plainColor;
            Material bodyMaterial = theme.PumpMaterial(bodyColor);
            if (!BuildFruitBulb(theme, bodyColor, bodyMaterial)       // fruit skin: a squeeze bulb instead (PumpView.Fruit.cs)
                && !BuildSkinBulb(theme, bodyColor, bodyMaterial))     // symbols and mono skins: a bulb too (PumpView.Symbols.cs)
            {
                m_BodyMesh = CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.17f, 0.2f, 0f, 0.3f, 0.09f, false));
                m_BodyMesh.name = "PumpBody";
                body.AddComponent<MeshFilter>().sharedMesh = m_BodyMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = bodyMaterial;
            }

            // Supply queue: same-sized blocks in the pump's colour. Each pump stroke takes the front one.
            if (supplyCount > 0)
            {
                m_SupplyMesh = CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.27f, 0.13f, 0f, 0.25f, 0.07f, false));
                m_SupplyMesh.name = "PumpSupply";
                m_Supply = new Transform[supplyCount];
                for (int i = 0; i < supplyCount; i++) m_Supply[i] = SupplyBlock("Supply " + i, bodyMaterial);
                m_Entering = SupplyBlock("Supply (entering)", bodyMaterial);
                m_Entering.gameObject.SetActive(false);
            }

            // Nozzle, pointing forward (+Z)
            var nozzle = Part(PrimitiveType.Cylinder, "Nozzle", transform, theme.pumpNozzle);
            nozzle.localPosition = new Vector3(0f, 0.14f, 0.38f);
            nozzle.localRotation = Quaternion.Euler(90f, 0f, 0f);
            nozzle.localScale = new Vector3(0.2f, 0.13f, 0.2f);

            m_Tip = Part(PrimitiveType.Cylinder, "Tip", transform, theme.pumpKnob);
            m_Tip.localPosition = new Vector3(0f, 0.14f, 0.5f);
            m_Tip.localRotation = Quaternion.Euler(90f, 0f, 0f);
            m_Tip.localScale = new Vector3(0.27f, 0.035f, 0.27f);

            BuildBlowMarks(theme);   // arrows on the floor in front: "it grows this way"

            // Linked pump: a collar in the group's colour, the same one the hose to its partner has.
            if (data.link > 0)
            {
                var collar = Part(PrimitiveType.Cylinder, "Link collar", m_Body, LinkMaterial(data.link));
                collar.localPosition = new Vector3(0f, 0.13f, 0f);
                collar.localScale = new Vector3(0.8f, 0.035f, 0.8f);
                var band = Part(PrimitiveType.Cylinder, "Link band", transform, LinkMaterial(data.link));
                band.localPosition = new Vector3(0f, 0.14f, 0.3f);
                band.localRotation = Quaternion.Euler(90f, 0f, 0f);
                band.localScale = new Vector3(0.25f, 0.025f, 0.25f);
            }

            // Plunger: rod + handle (a fruit bulb has none: it is squeezed)
            if (m_IsBulb) return;
            var plunger = new GameObject("Plunger");
            m_Plunger = plunger.transform;
            m_Plunger.SetParent(transform, false);

            var rod = Part(PrimitiveType.Cylinder, "Rod", m_Plunger, theme.pumpNozzle);
            rod.localPosition = new Vector3(0f, 0.38f, -0.03f);
            rod.localScale = new Vector3(0.07f, 0.13f, 0.07f);

            var handle = Part(PrimitiveType.Cylinder, "Handle", m_Plunger, theme.pumpKnob);
            handle.localPosition = new Vector3(0f, 0.52f, -0.03f);
            handle.localRotation = Quaternion.Euler(0f, 0f, 90f);
            handle.localScale = new Vector3(0.1f, 0.19f, 0.1f);
        }

        // ---------------------------------------------------------------- "grows this way" marks

        Transform[] m_BlowMarks;
        static Mesh s_BlowMesh;

        /// <summary>
        /// Two small arrowheads on the floor in front of the nozzle, pointing the way the pump blows, in the colour
        /// of the nozzle's tip. Testers could not tell what a pump is or what it does; this shows where to stand
        /// and which way the blob will grow. The blob covers them when it stands there.
        /// </summary>
        void BuildBlowMarks(GameTheme theme)
        {
            if (theme == null || theme.pumpKnob == null) return;
            if (s_BlowMesh == null)
            {
                s_BlowMesh = new Mesh { name = "Pump Blow Mark" };
                s_BlowMesh.vertices = new[]
                {
                    new Vector3(0f, 0f, 0.17f), new Vector3(0.3f, 0f, -0.1f), new Vector3(0.3f, 0f, -0.27f),
                    new Vector3(0f, 0f, 0f), new Vector3(-0.3f, 0f, -0.27f), new Vector3(-0.3f, 0f, -0.1f)
                };
                s_BlowMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                s_BlowMesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
                s_BlowMesh.RecalculateBounds();
            }
            m_BlowMarks = new Transform[2];
            for (int i = 0; i < m_BlowMarks.Length; i++)
            {
                var go = new GameObject("Blow mark " + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = s_BlowMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = theme.pumpKnob;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                m_BlowMarks[i] = go.transform;
            }
            UpdateBlowMarks();
        }

        void UpdateBlowMarks()
        {
            if (m_BlowMarks == null) return;
            // A slow wave runs through them away from the pump.
            float time = Time.time * 3.2f + m_Phase;
            for (int i = 0; i < m_BlowMarks.Length; i++)
            {
                float wave = Mathf.Max(0f, Mathf.Sin(time - i * 1.3f));
                float size = 0.5f + 0.1f * wave;
                // The pump sits on top of the wall; the floor is WallHeight below it. Just above the floor pad.
                m_BlowMarks[i].localPosition = new Vector3(0f, -BoardView.WallHeight + BlowMarkLift, 0.86f + i * 0.2f + 0.03f * wave);
                m_BlowMarks[i].localScale = new Vector3(size, 1f, size);
            }
        }

        /// <summary>Height of the floor marks above the floor level (clear of the floor pad).</summary>
        const float BlowMarkLift = 0.05f;

        Transform SupplyBlock(string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m_SupplyMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            FruitSupplyRind(go.transform);
            SkinSupplyTop(go.transform);
            return go.transform;
        }

        static Vector3 Slot(float index)
        {
            return new Vector3(0f, 0f, -(SlotStart + SlotStep * index));
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            BoardView.StripCollider(go);
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        /// <summary>Armed = the blob is touching the nozzle, one more push will inflate it.</summary>
        public void SetArmed(bool armed)
        {
            m_Armed = armed;
        }

        /// <param name="feed">True when the stroke really inflated the blob: one spare block goes in.</param>
        public void Fire(bool feed)
        {
            m_Press = 1f;
            if (feed && m_Supply != null) m_Feed = 1f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            m_Press = Mathf.MoveTowards(m_Press, 0f, dt * 3.2f);
            m_ArmedBlend = Mathf.MoveTowards(m_ArmedBlend, m_Armed ? 1f : 0f, dt * 6f);

            // Quick push down, springy return.
            float p = m_Press;
            float push = p > 0.75f ? (1f - p) / 0.25f : Mathf.Sin(p / 0.75f * Mathf.PI * 0.5f);
            float wobble = Mathf.Sin((1f - p) * 22f) * p * 0.25f;

            float bob = Mathf.Sin(Time.time * 7f + m_Phase) * 0.035f * m_ArmedBlend;
            float idle = Mathf.Sin(Time.time * 1.6f + m_Phase) * 0.008f;

            if (m_Plunger != null)
                m_Plunger.localPosition = new Vector3(0f, -0.15f * push + bob + idle + 0.03f * m_ArmedBlend, 0f);

            if (m_Body != null)
            {
                float squash = (push * 0.14f + wobble * 0.08f) * m_SquashGain;
                m_Body.localScale = new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f);
                // Recoil: the stroke kicks the pump back from the nozzle, then it settles with a wobble.
                m_Body.localPosition = new Vector3(0f, 0f, -0.09f * push - 0.03f * wobble);
            }

            UpdateSupply(dt);
            UpdateBlowMarks();

            if (m_Tip != null)
            {
                float pulse = 1f + 0.12f * m_ArmedBlend * (0.5f + 0.5f * Mathf.Sin(Time.time * 7f + m_Phase)) + push * 0.35f;
                m_Tip.localScale = new Vector3(0.27f * pulse, 0.035f, 0.27f * pulse);
            }
        }

        void UpdateSupply(float dt)
        {
            if (m_Supply == null) return;

            m_Feed = Mathf.MoveTowards(m_Feed, 0f, dt * 4.2f);
            float t = 1f - m_Feed;
            t = t * t * (3f - 2f * t);                 // 0 -> 1 while the queue steps forward
            bool feeding = m_Feed > 0f;

            for (int i = 0; i < m_Supply.Length; i++)
            {
                // Everyone shuffles one place forward; a fresh block pops in at the back.
                Vector3 p = Slot(i + (1f - t));
                float wave = Mathf.Sin(Time.time * (3f + 5f * m_ArmedBlend) + m_Phase - i * 0.9f);
                p.y = Mathf.Max(0f, wave) * (0.02f + 0.05f * m_ArmedBlend) + Mathf.Sin(t * Mathf.PI) * 0.06f;
                m_Supply[i].localPosition = p;
                float s = feeding && i == m_Supply.Length - 1 ? t : 1f;
                m_Supply[i].localScale = new Vector3(s, s, s);
            }

            // The block that was at the front slides into the pump and is gone.
            m_Entering.gameObject.SetActive(feeding);
            if (feeding)
            {
                m_Entering.localPosition = Vector3.Lerp(Slot(0f), new Vector3(0f, 0.02f, -0.22f), t);
                float s = Mathf.Lerp(1f, 0.25f, t);
                m_Entering.localScale = new Vector3(s, s, s);
            }
        }

        void OnDestroy()
        {
            if (m_SupplyMesh != null) Destroy(m_SupplyMesh);
            if (m_BodyMesh != null) Destroy(m_BodyMesh);
            if (m_SupplyRindMesh != null) Destroy(m_SupplyRindMesh);
            if (m_SupplyBandMesh != null) Destroy(m_SupplyBandMesh);
        }
    }
}
