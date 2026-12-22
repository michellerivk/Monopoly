using UnityEngine;
using UnityEngine.UI;

namespace GameFeedback
{
    // Shows particles inside a window. Unity's own particles stay behind windows that are drawn over the whole screen.
    // All particles are drawn as one picture, so no objects are created.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiParticles : MaskableGraphic
    {
        [SerializeField] private UiParticleSO settings;
        [Tooltip("Where the particles start. If this is empty, they start anywhere in the own rectangle.")]
        [SerializeField] private RectTransform source;
        [Tooltip("Plays by itself each time it is switched on, for example with its window.")]
        [SerializeField] private bool playWhenShown;

        // Unity's own random numbers belong to the dice.
        private readonly System.Random random = new();

        private UiParticleMotion motion;
        private float due;
        private bool isPlayDue;

        public override Texture mainTexture =>
            settings != null && settings.Feel.Picture != null ? settings.Feel.Picture.texture : s_WhiteTexture;

        // Something without settings is only drawn as nothing, because the Editor also draws it outside of Play Mode.
        private UiParticleMotion Motion =>
            motion ??= settings == null ? null : new UiParticleMotion(settings.Feel, random);

        public void Play() => AddBurst(null);

        public void PlayAt(Vector3 worldPosition) => AddBurst(rectTransform.InverseTransformPoint(worldPosition));

        protected override void OnEnable()
        {
            base.OnEnable();
            isPlayDue = playWhenShown;
        }

        protected override void OnDisable()
        {
            motion?.Clear();
            due = 0f;
            base.OnDisable();
        }

        private void Update()
        {
            if (!Application.isPlaying || Motion == null) return;

            if (isPlayDue) Play();
            isPlayDue = false;

            int before = motion.Count;
            float seconds = FeedbackClock.Step;
            motion.Advance(seconds);
            for (due += settings.Feel.PerSecond * seconds; due >= 1f; due--) motion.Add(NextStart());
            if (before > 0 || motion.Count > 0) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (motion == null) return;

            Sprite picture = settings.Feel.Picture;
            Vector4 part = picture == null ? new Vector4(0f, 0f, 1f, 1f) : UnityEngine.Sprites.DataUtility.GetOuterUV(picture);
            for (int index = 0; index < motion.Count; index++) Draw(mesh, motion[index], part);
        }

        private void AddBurst(Vector2? start)
        {
            if (!isActiveAndEnabled || Motion == null) return;

            for (int number = 0; number < settings.Feel.Burst; number++) motion.Add(start ?? NextStart());
            SetVerticesDirty();
        }

        private Vector2 NextStart()
        {
            if (source != null) return rectTransform.InverseTransformPoint(source.TransformPoint(source.rect.center));

            Rect area = rectTransform.rect;
            return area.min + Vector2.Scale(area.size, new Vector2(Chance(), Chance()));
        }

        private float Chance() => (float)random.NextDouble();

        private void Draw(VertexHelper mesh, UiParticle particle, Vector4 part)
        {
            float angle = particle.Angle * Mathf.Deg2Rad;
            Vector2 right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (particle.Size / 2f);
            Vector2 up = new(-right.y, right.x);
            Color32 tint = particle.Color * color;
            int first = mesh.currentVertCount;

            mesh.AddVert(particle.Position - right - up, tint, new Vector2(part.x, part.y));
            mesh.AddVert(particle.Position - right + up, tint, new Vector2(part.x, part.w));
            mesh.AddVert(particle.Position + right + up, tint, new Vector2(part.z, part.w));
            mesh.AddVert(particle.Position + right - up, tint, new Vector2(part.z, part.y));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
