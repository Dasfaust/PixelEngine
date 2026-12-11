using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace PixelEngine.Presentation
{
    /// <summary>
    /// Pure layout math for the pose-addressed atlas background, split out so a test
    /// can drive it without a scene.
    ///
    /// Atlas layout: a grid of <c>columns</c> by <c>rows</c> cells in UV space, origin
    /// bottom-left. Pose 0..columns-1 addresses row 0, column = pose, and a fractional
    /// pose slides the region by pose × cell width. Repeat wrap carries a slide through
    /// the atlas edge, so the answered x is unbounded: x and x+1 name the same pixels.
    /// The nadir pose (<c>columns</c> and above) addresses row 1, column 0. Row 1
    /// exists for the nadir image alone; its other columns carry no pose.
    ///
    /// The answered rect is the texture region a RawImage must show to display the
    /// pose at a given zoom. Zoom 1 shows the whole cell. Larger zoom shrinks the
    /// region toward the cell center, so the cell center stays on the view center.
    /// The region's pixel aspect equals the view aspect: the cell's spare axis crops,
    /// and the region stays inside its row band. The crop rule keeps a bake aspect and
    /// a window aspect from agreeing, and a window resize rescales UVs with no rebake.
    ///
    /// UV units are normalized by the texture size, so the view aspect and the UV
    /// aspect differ by the texture aspect: a rect is a square in UV units when the
    /// texture is 16:9, and it is a square in pixels when the texture is 1:1. The
    /// crop therefore divides the view aspect by the texture aspect
    /// (width over height), and the answered width and height stay UV units.
    /// </summary>
    public static class AtlasBackgroundLayout
    {
        public static Rect CellRect(float pose, int columns, int rows, float zoomFactor, float viewAspect, float textureAspect)
        {
            bool nadir = pose >= columns;
            float cellW = 1f / columns;
            float cellH = 1f / rows;
            float centerX = nadir ? 0.5f * cellW : (pose + 0.5f) * cellW;
            float centerY = nadir ? 1.5f * cellH : 0.5f * cellH;

            float zoom = math.max(zoomFactor, 1f);
            float uvAspect = math.max(viewAspect / math.max(textureAspect, 0.0001f), 0.0001f);
            float zoomW = cellW / zoom;
            float zoomH = cellH / zoom;

            // Crop the zoom rect to the view aspect in UV units, inside the zoom
            // rect. The min keeps both axes inside: width caps at the zoom width,
            // and the matching height caps at the zoom height.
            float w = math.min(zoomW, zoomH * uvAspect);
            float h = w / uvAspect;

            return new Rect(centerX - w * 0.5f, centerY - h * 0.5f, w, h);
        }


        /// <summary>
        /// Quantize a pose to whole slide steps: <c>stepsPerCell</c> steps cover one
        /// cell, so each answered move is <c>1 / stepsPerCell</c> of a cell. A step
        /// is a whole background pixel when the step count divides the cell width in
        /// pixels evenly, which is the rotation-duration rule the plan authors as N.
        /// The quantization is the snap: answered poses sit on the step grid, so the
        /// slide lands one whole step per crossed threshold and stands between them.
        /// </summary>
        public static float QuantizedPose(float pose, int stepsPerCell)
        {
            float steps = math.max(stepsPerCell, 1);
            return math.round(pose * steps) / steps;
        }
    }

    /// <summary>
    /// Pose-addressed atlas background: drives a RawImage from a baked atlas texture,
    /// answered by camera pose. The background answer for a snapped orthographic
    /// camera lives in texture space, because a rotation in geometry lands the image
    /// at sub-pixel positions and the stars shimmer.
    ///
    /// The caller names a pose (see <see cref="AtlasBackgroundLayout"/> for the atlas
    /// layout rule). Pose is a float: a fractional pose slides the answered region
    /// between cells, and Repeat wrap carries the slide through the atlas edge, so a
    /// rotation that names live yaw gives a slide that ends exactly when the
    /// rotation does. The game layer owns the pose model; this component takes a pose
    /// value, a grid shape, and an atlas texture, and no game concept crosses the seam.
    ///
    /// Sampling modes (BG3, behind the shipped toggle):
    /// - BilinearPointSampling answers the slide continuously, and the sampling
    ///   material (PixelEngine/Atlas UI Sample with _TEXEL_BLEND) snaps UVs to texel
    ///   centers when a texel covers at least one pixel, and blends when a texel
    ///   minifies below one.
    /// - QuantizedSnap quantizes the answered pose to whole slide steps
    ///   (<see cref="AtlasBackgroundLayout.QuantizedPose"/>, N steps per cell), and
    ///   the sampling material (the same shader, keyword off) hard-snaps to texel
    ///   centers. The step grid holds the slide between crossings, so the slide
    ///   moves in whole background pixels when N divides the cell width in pixels.
    /// A mode whose material is empty answers with the default UI material, which
    /// samples the atlas at the texture's own filter mode.
    ///
    /// Nadir fade: an optional second RawImage answers the nadir cell at a
    /// caller-named alpha, so a pitch move cross-fades the yaw view into the top-down
    /// view with no rotation and no slide. The base layer keeps answering the yaw pose
    /// under it, and the caller owns when that pose freezes.
    ///
    /// The read region is fixed: the cell whole, screen divided by the upscale
    /// texels, at every camera zoom. Zoom magnifies the world and leaves the
    /// backdrop alone, so the sampler's scale stays a constant integer and zoom
    /// never resamples a texel grid. Parallax travel moves the region across the
    /// atlas; the region itself keeps its size.
    ///
    /// Texture rules (importer-side, not enforced here): the atlas needs
    /// <c>mipMaps = off</c> and <c>wrapMode = Repeat</c> for the slide rule that the
    /// yaw strip wraps through the atlas edge. The bilinear sampling path needs
    /// <c>filterMode = Bilinear</c>, which its snapping converts into point sampling
    /// at texel scale; a Point-filtered atlas keeps the default-material answer crisp
    /// and leaves the sub-texel blend path flat.
    /// </summary>
    [ExecuteAlways]
    public class AtlasBackground : MonoBehaviour
    {
        [SerializeField] private SubpixelCameraBase parentCamera;
        [SerializeField] private CameraConfig cameraConfig;
        [SerializeField] private RawImage outputImage;
        [Tooltip("Optional second RawImage that answers the nadir cell at the SetNadirFade alpha. Leave empty to answer the nadir pose on the base layer.")]
        [SerializeField] private RawImage nadirImage;
        [SerializeField] private Texture2D atlas;
        [Tooltip("Yaw cells in the atlas grid: the atlas width is this many cells. The nadir pose is index `columns`, in the second row.")]
        [SerializeField] private int columns = 8;
        [Tooltip("Cell rows in the atlas grid. Two rows: yaw cells in row 0, the nadir image in row 1.")]
        [SerializeField] private int rows = 2;
        [Tooltip("The subpixel viewport shader the background samples through. The runtime copy carries the atlased keyword: the viewport UV is carried into the selected atlas cell and the original snap-and-ramp answers it. The cell index and the zoom level are the only two things the material ever hears.")]
        [SerializeField] private Material atlasedMaterial;

        private float pose;
        private float nadirFade;
        private Rect lastRect = Rect.zero;
        private Material appliedMaterial;
        private Material nadirMaterialInstance;

        private void OnDestroy()
        {
            ViewportMaterialRuntime.Release(appliedMaterial);
            if (nadirMaterialInstance != null)
            {
                // Edit-mode domain reloads run OnDestroy outside play mode, where Destroy
                // is forbidden: the immediate variant releases the instance there too.
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(nadirMaterialInstance);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(nadirMaterialInstance);
                }
                nadirMaterialInstance = null;
            }
        }
        private bool missingReported;

        /// <summary>The pose value that reads the nadir cell (row 1, column 0).</summary>
        public int NadirPoseIndex => columns;

        /// <summary>Yaw cells in the atlas grid: the atlas width is this many cells. A bake sizes
        /// its strip from this number, so the bake and the rig name one grid.</summary>
        public int Columns => columns;

        /// <summary>Cell rows in the atlas grid: row 0 carries the yaw cells, row 1 the nadir image.
        /// Two is the smallest grid the nadir rule can live in.</summary>
        public int Rows => rows;

        /// <summary>The pose the component answers right now, slide fractions included.</summary>
        public float Pose => pose;

        /// <summary>The alpha the nadir layer answers with, 0..1.</summary>
        public float NadirFade => nadirFade;

        /// <summary>True when a nadir fade layer is assigned, so the caller cross-fades
        /// instead of naming the nadir pose.</summary>
        public bool HasNadirLayer => nadirImage != null;

        public void SetAtlas(Texture2D value)
        {
            atlas = value;
            SyncImages();
            Apply();
        }

        public void SetPose(float value)
        {
            pose = value;
            Apply();
        }

        public void SetNadirFade(float value)
        {
            nadirFade = math.clamp(value, 0f, 1f);
            Apply();
        }

        private void OnEnable()
        {
            if (parentCamera != null)
            {
                parentCamera.OnCameraSnapped.AddListener(OnCameraSnapped);
            }
            SyncImages();
            Apply();
        }

        private void OnDisable()
        {
            if (parentCamera != null)
            {
                parentCamera.OnCameraSnapped.RemoveListener(OnCameraSnapped);
            }
        }

        private void Start()
        {
            SyncImages();
            Apply();
        }

        private void Update()
        {
            // The canvas rescales the RawImage rect on a window resize, and the view
            // aspect rides that rect. Poll the rect the way the sibling components poll
            // Screen.width/height, so a resize re-answers with no rebake.
            if (outputImage == null)
            {
                return;
            }
            Rect rect = outputImage.rectTransform.rect;
            if (rect.width != lastRect.width || rect.height != lastRect.height)
            {
                Apply();
            }
        }

        private void OnCameraSnapped(float3 referencePosition)
        {
            Apply();
        }

        private void SyncImages()
        {
            // The texture binds to each RawImage; Apply assigns the sampling-mode
            // material. A custom material answers its own uniform contract, and
            // uvRect passes through as geometry UV.
            if (outputImage != null)
            {
                outputImage.texture = atlas;
            }
            if (nadirImage != null)
            {
                nadirImage.texture = atlas;
            }
        }

        private void Apply()
        {
            if (outputImage == null || atlas == null)
            {
                if (!missingReported)
                {
                    missingReported = true;
                    Debug.LogError("AtlasBackground: outputImage or atlas is missing, so the background answers nothing.", this);
                }
                return;
            }
            missingReported = false;

            Rect view = outputImage.rectTransform.rect;

            // The read region stays the cell whole at every camera zoom: the box the
            // sampler answers is a fixed screen-divided-by-upscale texel count, and a
            // fixed box never resamples a texel grid under zoom. The parallax modifier
            // no longer shrinks the region; travel moves it across the atlas instead.
            // The read window carries the parallax zoom: it shrinks with the parent
            // camera's UV zoom at the modifier rate, so the backdrop magnifies under
            // zoom. The box the sampler answers stays fixed below at the cell whole,
            // and the zoom scale applies to the uv before the atlas correction runs.
            float zoom = 1f;
            if (parentCamera != null && cameraConfig != null)
            {
                zoom = 1f + (parentCamera.GetUVZoomLevel() - 1f) * cameraConfig.backgroundParallaxModifier;
            }

            lastRect = view;

            // The material only ever hears two things: which cell the screen reads and
            // the zoom level. Both ride as material uniforms on runtime copies, so the
            // authored assets never take a write, and the uv rects stay at their authored
            // full quad: the cell mapping and the zoom live in the shader now.
            // The shader's tile math reads index `columns + k` for yaw cell k and
            // index 0 for the nadir cell: the tile rows flip against the raw row
            // number, so the yaw cell rides one grid row up in the index.
            int yawCell = (int)math.floor(pose);
            yawCell = ((yawCell % columns) + columns) % columns;
            int baseCell = columns + yawCell;
            // The slide rides the pose's fraction of a cell, so the read window travels
            // across the strip row between whole-cell steps. The nadir cell is a single
            // picture and never slides.
            float slide = pose - math.floor(pose);

            Material baseMaterial = ViewportMaterialRuntime.Acquire(atlasedMaterial);
            if (baseMaterial != null)
            {
                baseMaterial.EnableKeyword("_ATLASED");
                baseMaterial.SetVector("_AtlasSizeRange", new Vector4(columns, rows, baseCell, columns * rows));
                baseMaterial.SetFloat("_ZoomLevel", zoom);
                baseMaterial.SetVector("_AtlasSlide", new Vector4(slide, 0f, 0f, 0f));
                baseMaterial.SetFloat("_AtlasCellAspect",
                    (atlas.width / (float)columns) / (atlas.height / (float)rows));
                // The background composites over the canvas, not over the world's black
                // clear: standard UI alpha blending and no depth write.
                baseMaterial.SetFloat("_SrcBlend", 5f);
                baseMaterial.SetFloat("_DstBlend", 10f);
                baseMaterial.SetFloat("_ZWrite", 0f);
                baseMaterial.SetFloat("_Cull", 0f);
            }
            if (baseMaterial != appliedMaterial)
            {
                appliedMaterial = baseMaterial;
                outputImage.material = baseMaterial;
            }

            if (nadirImage != null)
            {
                // The runtime copy cache answers one copy per authored material, so the two
                // layers cannot share it: the nadir write would clobber the base cell. The
                // nadir layer owns its own instance instead.
                if (nadirMaterialInstance == null && atlasedMaterial != null)
                {
                    nadirMaterialInstance = new Material(atlasedMaterial);
                }
                if (nadirMaterialInstance != null)
                {
                    nadirMaterialInstance.EnableKeyword("_ATLASED");
                    nadirMaterialInstance.SetVector("_AtlasSizeRange", new Vector4(columns, rows, 0, columns * rows));
                    nadirMaterialInstance.SetFloat("_ZoomLevel", zoom);
                    nadirMaterialInstance.SetVector("_AtlasSlide", Vector4.zero);
                    nadirMaterialInstance.SetFloat("_AtlasCellAspect",
                        (atlas.width / (float)columns) / (atlas.height / (float)rows));
                    nadirMaterialInstance.SetFloat("_SrcBlend", 5f);
                    nadirMaterialInstance.SetFloat("_DstBlend", 10f);
                    nadirMaterialInstance.SetFloat("_ZWrite", 0f);
                    nadirMaterialInstance.SetFloat("_Cull", 0f);
                    nadirImage.material = nadirMaterialInstance;
                }
                nadirImage.color = new Color(1f, 1f, 1f, nadirFade);
            }
        }
    }
}
