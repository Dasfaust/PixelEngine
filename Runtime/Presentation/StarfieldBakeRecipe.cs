using System;
using UnityEngine;
using Unity.Mathematics;

namespace PixelEngine.Presentation
{
    /// <summary>
    /// One authored parameter set for a starfield bake pass, and the seed-to-parameter table that
    /// derives it. A seed int drives every authored number through <see cref="SeedStream"/>, so the
    /// same seed names the same parameters on the machine that derives them, and no authored field
    /// sits outside the range the bake shader declares.
    ///
    /// Two recipes come from one seed. The strip recipe bakes the yaw ring: deep-space gradient, one
    /// nebula band with its wash and dust lane, and three star layers. The nadir recipe bakes the
    /// top-down cell from the same seed with <see cref="StarfieldBakeRules.NadirStarStrength"/> star
    /// strength: crisp star dots live only on the layer that rolls with a nadir yaw press, so the
    /// baked top-down picture is soft haze.
    ///
    /// Band widths and the band offset are authored as fractions of the cell height, so a bake at
    /// another resolution keeps the same picture shape. The factory turns each fraction into field
    /// pixels, the unit the shader reads.
    ///
    /// <see cref="WriteToMaterial"/> writes one pass's numbers onto a material, together with
    /// <c>_FieldDims</c>: the bake target size, which is also the period every lattice inside the
    /// field wraps at.
    ///
    /// The struct is <c>[Serializable]</c> so a MonoBehaviour can carry one as an Inspector field. The
    /// bake driver does: an authored override holds the numbers a person tuned, and Unity writes the
    /// fields into the scene only when the type carries the attribute. Without it a
    /// <c>[SerializeField]</c> field of this type is ignored, the Inspector shows nothing, and the
    /// override reads the struct's default values in play mode.
    /// </summary>
    [Serializable]
    public struct StarfieldBakeRecipe
    {
        public int Seed;

        /// <summary>The cell height in texels the pixel-unit fields were authored against: the band
        /// offset and the band width are fractions of this number.</summary>
        public int CellHeight;

        public Color DeepTop;
        public Color DeepBottom;
        public int GradientBands;

        /// <summary>The phase of the spine wave, in degrees. The band's center line is a sine of the
        /// strip fraction, and this phase shifts the sine, so one seed keeps its band's sway.</summary>
        public float NebulaAngleDegrees;

        /// <summary>The spine wave's first amplitude, in field pixels: the height the sine swings
        /// above and below its offset.</summary>
        public float NebulaWaveAmplitudePixels;

        /// <summary>The spine wave's second harmonic amplitude, in field pixels: the smaller bend at
        /// twice the frequency that keeps the wave from reading as one plain sine.</summary>
        public float NebulaWaveSecondAmplitudePixels;
        public float NebulaOffsetPixels;
        public float NebulaWidthPixels;
        public float NebulaScale;

        /// <summary>How much of each FBM octave reads ridged instead of smooth. The smooth octaves
        /// carry the cloud mass and the ridged octaves carry the filament wisps; a full ridge at a
        /// small scale reads as chaos rather than as a nebula.</summary>
        public float NebulaRidgeMix;

        /// <summary>A multiplier on the detail scale the seed drew. A smaller number carries the
        /// cloud mass at a larger feature size, so the band reads as wisps instead of speckle.</summary>
        public float NebulaFilamentScale;

        /// <summary>A multiplier on the lane scale the seed drew. A smaller number carries the dust
        /// lanes wider, so they read as pillars instead of smudges.</summary>
        public float NebulaDustScale;
        public float NebulaWarpPixels;

        /// <summary>How far the band's borders wander in field pixels: the across-band distance
        /// shifts on a wrapped noise before the band mask reads it, so the edges snake instead of
        /// tracing one smooth function of the spine.</summary>
        public float NebulaEdgeWarp;

        /// <summary>How strongly a broad temperature field re-ranges the ramp walk: hot regions
        /// run the full walk to the bright core, cold regions top out at a mid stop. Zero keeps one
        /// uniform ramp across the band.</summary>
        public float NebulaTempSplit;
        public float NebulaFloor;
        public float NebulaContrast;
        public int NebulaBands;
        public float NebulaCover;
        /// <summary>The eight stops the nebula color walks, dense edge to bright core. The seed
        /// picks one family from the rules table, and every stop is an ENDESGA-64 entry, so the
        /// band flows inside one palette family.</summary>
        public Color NebulaRamp0;
        public Color NebulaRamp1;
        public Color NebulaRamp2;
        public Color NebulaRamp3;
        public Color NebulaRamp4;
        public Color NebulaRamp5;
        public Color NebulaRamp6;
        public Color NebulaRamp7;

        /// <summary>The warm umber the dust lanes tint an occluded edge before the density drops
        /// to deep space.</summary>
        public Color DustTint;
        public float LaneScale;
        public float LaneDepth;

        /// <summary>The ionization cavities carved into the band: how many pockets the seed places,
        /// the radius as a fraction of the cell height, the wall wobble, the core fill weight, the
        /// rim weight, and the warm ionization color the rim steps in.</summary>
        public int CavityCount;
        public float CavityRadius;
        public float CavityWobble;

        /// <summary>How deeply a wrapped noise field carves the pocket wall, so the wall runs in
        /// lobes and inlets instead of a wobbled circle.</summary>
        public float CavityCarve;

        /// <summary>How strongly the wall stretches along the pocket's shock direction: the rim
        /// runs thick and bright downstream and thin upstream, and the gas bubble rides the calm
        /// side.</summary>
        public float CavityShock;
        public float CavityCore;
        public float CavityRim;
        public Color CavityRimColor;

        /// <summary>How many flat plateaus the dust silhouette quantizes to. Zero keeps the smooth
        /// gradient; three to six read as stepped pillars.</summary>
        public int DustQuant;

        /// <summary>The BG11c cosmic features: the secondary emission veil that covers the whole
        /// strip like a dust layer — three seed tints the veil's hue drifts between, the veil weight,
        /// and how thin the veil runs inside the nebula band — plus one or two open star cluster
        /// pockets that boost the star layers, and a count of distant pixel galaxies with cores and
        /// halos drawn from the plan's lists. The hero stars with pointy bits ride the star field's
        /// own fraction, not a separate count.</summary>
        public Color SecondaryTint;
        public Color SecondaryTintB;
        public Color SecondaryTintC;
        public float SecondaryCloud;
        public float SecondaryBandThin;
        public int ClusterCount;
        public float ClusterBoost;
        public int GalaxyCount;
        public Color GalaxyCore;
        public Color GalaxyHalo;
        public Color GalaxyCoreB;
        public Color GalaxyHaloB;

        /// <summary>The star pixel scheme: a single pixel, a three by three cross, and a five by
        /// five cross with a three by three square, each band fading to a darker color toward the
        /// edges; three hero shapes rolled per star at a low fraction; and the size-mix knob that
        /// sets how many stars draw a bigger shape without ever scaling a pixel.</summary>
        public float StarStrength;
        public float StarDensity;
        public float StarSizeMix;
        public float StarEdgeDark;
        public float HeroFraction;
        public Color StarCool;
        public Color StarWarm;

        public float Exposure;
        public int PaletteBands;

        static readonly int FieldDimsId = Shader.PropertyToID("_FieldDims");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int DeepTopId = Shader.PropertyToID("_DeepTop");
        static readonly int DeepBottomId = Shader.PropertyToID("_DeepBottom");
        static readonly int GradientBandsId = Shader.PropertyToID("_GradientBands");
        static readonly int NebulaAngleId = Shader.PropertyToID("_NebulaAngle");
        static readonly int NebulaWaveAmpId = Shader.PropertyToID("_NebulaWaveAmp");
        static readonly int NebulaWaveAmp2Id = Shader.PropertyToID("_NebulaWaveAmp2");
        static readonly int NebulaOffsetId = Shader.PropertyToID("_NebulaOffset");
        static readonly int NebulaWidthId = Shader.PropertyToID("_NebulaWidth");
        static readonly int NebulaScaleId = Shader.PropertyToID("_NebulaScale");
        static readonly int NebulaRidgeMixId = Shader.PropertyToID("_NebulaRidgeMix");
        static readonly int NebulaDustScaleId = Shader.PropertyToID("_NebulaDustScale");
        static readonly int NebulaWarpId = Shader.PropertyToID("_NebulaWarp");
        static readonly int NebulaEdgeWarpId = Shader.PropertyToID("_NebulaEdgeWarp");
        static readonly int NebulaTempSplitId = Shader.PropertyToID("_NebulaTempSplit");
        static readonly int NebulaFloorId = Shader.PropertyToID("_NebulaFloor");
        static readonly int NebulaContrastId = Shader.PropertyToID("_NebulaContrast");
        static readonly int NebulaBandsId = Shader.PropertyToID("_NebulaBands");
        static readonly int NebulaCoverId = Shader.PropertyToID("_NebulaCover");
        static readonly int NebulaRamp0Id = Shader.PropertyToID("_NebulaRamp0");
        static readonly int NebulaRamp1Id = Shader.PropertyToID("_NebulaRamp1");
        static readonly int NebulaRamp2Id = Shader.PropertyToID("_NebulaRamp2");
        static readonly int NebulaRamp3Id = Shader.PropertyToID("_NebulaRamp3");
        static readonly int NebulaRamp4Id = Shader.PropertyToID("_NebulaRamp4");
        static readonly int NebulaRamp5Id = Shader.PropertyToID("_NebulaRamp5");
        static readonly int NebulaRamp6Id = Shader.PropertyToID("_NebulaRamp6");
        static readonly int NebulaRamp7Id = Shader.PropertyToID("_NebulaRamp7");
        static readonly int DustTintId = Shader.PropertyToID("_DustTint");
        static readonly int LaneScaleId = Shader.PropertyToID("_LaneScale");
        static readonly int LaneDepthId = Shader.PropertyToID("_LaneDepth");
        static readonly int DustQuantId = Shader.PropertyToID("_DustQuant");
        static readonly int CavityCountId = Shader.PropertyToID("_CavityCount");
        static readonly int CavityRadiusId = Shader.PropertyToID("_CavityRadius");
        static readonly int CavityWobbleId = Shader.PropertyToID("_CavityWobble");
        static readonly int CavityCarveId = Shader.PropertyToID("_CavityCarve");
        static readonly int CavityShockId = Shader.PropertyToID("_CavityShock");
        static readonly int CavityCoreId = Shader.PropertyToID("_CavityCore");
        static readonly int CavityRimId = Shader.PropertyToID("_CavityRim");
        static readonly int CavityRimColorId = Shader.PropertyToID("_CavityRimColor");
        static readonly int SecondaryTintId = Shader.PropertyToID("_SecondaryTint");
        static readonly int SecondaryTintBId = Shader.PropertyToID("_SecondaryTintB");
        static readonly int SecondaryTintCId = Shader.PropertyToID("_SecondaryTintC");
        static readonly int SecondaryCloudId = Shader.PropertyToID("_SecondaryCloud");
        static readonly int SecondaryBandThinId = Shader.PropertyToID("_SecondaryBandThin");
        static readonly int ClusterCountId = Shader.PropertyToID("_ClusterCount");
        static readonly int ClusterBoostId = Shader.PropertyToID("_ClusterBoost");
        static readonly int StarSizeMixId = Shader.PropertyToID("_StarSizeMix");
        static readonly int StarEdgeDarkId = Shader.PropertyToID("_StarEdgeDark");
        static readonly int HeroFractionId = Shader.PropertyToID("_HeroFraction");
        static readonly int GalaxyCountId = Shader.PropertyToID("_GalaxyCount");
        static readonly int GalaxyCoreId = Shader.PropertyToID("_GalaxyCore");
        static readonly int GalaxyHaloId = Shader.PropertyToID("_GalaxyHalo");
        static readonly int GalaxyCoreBId = Shader.PropertyToID("_GalaxyCoreB");
        static readonly int GalaxyHaloBId = Shader.PropertyToID("_GalaxyHaloB");
        static readonly int StarStrengthId = Shader.PropertyToID("_StarStrength");
        static readonly int StarDensityId = Shader.PropertyToID("_StarDensity");

        static readonly int StarCoolId = Shader.PropertyToID("_StarCool");
        static readonly int StarWarmId = Shader.PropertyToID("_StarWarm");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int PaletteBandsId = Shader.PropertyToID("_PaletteBands");

        /// <summary>The yaw-strip recipe for a seed: stars lit, one nebula band, its wash, and its
        /// dust lane. <c>cellHeight</c> is the cell's height in texels, the unit the band widths
        /// convert to.</summary>
        public static StarfieldBakeRecipe CreateStrip(int seed, int cellHeight)
        {
            return CreateStrip(seed, cellHeight, StarfieldBakeColorRanges.FromRules());
        }

        /// <summary>The yaw-strip recipe for a seed, drawing its colors inside an authored family. The
        /// layout numbers — the nebula's angle, offset, width, scale and warp, the band counts, the star
        /// lattice, the exposure — read the same ranges the rules table names, so an authored color family
        /// moves the sky and leaves the sky's shape where the seed put it. The draw order is unchanged, so
        /// one seed keeps the same layout under any family.</summary>
        public static StarfieldBakeRecipe CreateStrip(int seed, int cellHeight,
            in StarfieldBakeColorRanges ranges)
        {
            var stream = new SeedStream(StarfieldBakeRules.ClampSeed(seed));
            var recipe = CreateBase(seed, cellHeight, ref stream, ranges);
            recipe.StarStrength = 1f;
            recipe.StarSizeMix = 1f;
            return recipe;
        }

        /// <summary>The nadir-cell recipe for the same seed: the same sky, no lit stars, and a
        /// softer, wider haze. Reads the seed a second time in the same draw order, so one seed
        /// gives one strip and one nadir picture that share their sky.</summary>
        public static StarfieldBakeRecipe CreateNadir(int seed, int cellHeight)
        {
            return CreateNadir(seed, cellHeight, StarfieldBakeColorRanges.FromRules());
        }

        /// <summary>The nadir-cell recipe for a seed, drawing its colors inside an authored family. Reads
        /// the seed in the same draw order as <see cref="CreateStrip(int,int,StarfieldBakeColorRanges)"/>,
        /// so the strip and the nadir view share one sky under the same family.</summary>
        public static StarfieldBakeRecipe CreateNadir(int seed, int cellHeight,
            in StarfieldBakeColorRanges ranges)
        {
            var stream = new SeedStream(StarfieldBakeRules.ClampSeed(seed));
            var recipe = CreateBase(seed, cellHeight, ref stream, ranges);

            recipe.StarStrength = StarfieldBakeRules.NadirStarStrength;
            recipe.NebulaWidthPixels *= StarfieldBakeRules.NadirWidthScale;
            recipe.NebulaCover *= StarfieldBakeRules.NadirCoverScale;
            recipe.NebulaContrast *= StarfieldBakeRules.NadirContrastScale;
            recipe.NebulaWarpPixels *= StarfieldBakeRules.NadirWarpScale;
            recipe.NebulaScale *= StarfieldBakeRules.NadirScaleScale;
            recipe.GradientBands = math.max(StarfieldBakeRules.GradientBandsMin,
                recipe.GradientBands / StarfieldBakeRules.NadirGradientDivisor);
            recipe.DeepTop = StarfieldBakeRules.Scaled(recipe.DeepTop, StarfieldBakeRules.NadirDeepScale);
            recipe.DeepBottom = StarfieldBakeRules.Scaled(recipe.DeepBottom, StarfieldBakeRules.NadirDeepScale);
            recipe.Exposure *= StarfieldBakeRules.NadirExposureScale;
            recipe.PaletteBands = 0;
            return recipe;
        }

        /// <summary>Draw order for one seed. Both recipes read this order, so the strip and the
        /// nadir cell share their sky, and the recipe a seed names never depends on which factory
        /// ran first.</summary>
        static StarfieldBakeRecipe CreateBase(int seed, int cellHeight, ref SeedStream stream,
            in StarfieldBakeColorRanges ranges)
        {
            int height = math.max(cellHeight, 1);
            var recipe = new StarfieldBakeRecipe
            {
                Seed = StarfieldBakeRules.ClampSeed(seed),
                CellHeight = height
            };

            recipe.GradientBands = stream.IntRange(StarfieldBakeRules.GradientBandsMin, StarfieldBakeRules.GradientBandsMax);

            recipe.NebulaAngleDegrees = stream.Range(StarfieldBakeRules.NebulaAngleMin, StarfieldBakeRules.NebulaAngleMax);
            recipe.NebulaWaveAmplitudePixels = stream.Range(StarfieldBakeRules.NebulaWaveAmplitudeFractionMin,
                StarfieldBakeRules.NebulaWaveAmplitudeFractionMax) * height;
            recipe.NebulaWaveSecondAmplitudePixels = stream.Range(StarfieldBakeRules.NebulaWaveSecondAmplitudeFractionMin,
                StarfieldBakeRules.NebulaWaveSecondAmplitudeFractionMax) * height;
            recipe.NebulaOffsetPixels = stream.Range(StarfieldBakeRules.NebulaOffsetFractionMin,
                StarfieldBakeRules.NebulaOffsetFractionMax) * height;
            recipe.NebulaWidthPixels = stream.Range(StarfieldBakeRules.NebulaWidthFractionMin,
                StarfieldBakeRules.NebulaWidthFractionMax) * height;
            recipe.NebulaScale = stream.Range(StarfieldBakeRules.NebulaScaleMin, StarfieldBakeRules.NebulaScaleMax);
            recipe.NebulaRidgeMix = stream.Range(StarfieldBakeRules.NebulaRidgeMixMin, StarfieldBakeRules.NebulaRidgeMixMax);
            recipe.NebulaFilamentScale = stream.Range(StarfieldBakeRules.NebulaFilamentScaleMin, StarfieldBakeRules.NebulaFilamentScaleMax);
            recipe.NebulaDustScale = stream.Range(StarfieldBakeRules.NebulaDustScaleMin, StarfieldBakeRules.NebulaDustScaleMax);
            recipe.NebulaWarpPixels = stream.Range(StarfieldBakeRules.NebulaWarpMin, StarfieldBakeRules.NebulaWarpMax);
            recipe.NebulaFloor = stream.Range(StarfieldBakeRules.NebulaFloorMin, StarfieldBakeRules.NebulaFloorMax);
            recipe.NebulaContrast = stream.Range(StarfieldBakeRules.NebulaContrastMin, StarfieldBakeRules.NebulaContrastMax);
            recipe.NebulaBands = stream.IntRange(StarfieldBakeRules.NebulaBandsMin, StarfieldBakeRules.NebulaBandsMax);
            recipe.NebulaCover = stream.Range(StarfieldBakeRules.NebulaCoverMin, StarfieldBakeRules.NebulaCoverMax);

            int family = stream.IntRange(0, StarfieldBakeRules.NebulaFamilyCount - 1);
            var ramp = StarfieldBakeRules.NebulaFamilies[family];
            recipe.NebulaRamp0 = ramp[0];
            recipe.NebulaRamp1 = ramp[1];
            recipe.NebulaRamp2 = ramp[2];
            recipe.NebulaRamp3 = ramp[3];
            recipe.NebulaRamp4 = ramp[4];
            recipe.NebulaRamp5 = ramp[5];
            recipe.NebulaRamp6 = ramp[6];
            recipe.NebulaRamp7 = ramp[7];
            recipe.DustTint = StarfieldBakeRules.DustTints[stream.IntRange(0, StarfieldBakeRules.DustTintCount - 1)];

            // The sky follows the family: the ramp's edge color darkened into a deep-space pair, so
            // the band sits on a sky of its own hue instead of one that contrasts it. A picture read
            // called a crimson band on an indigo sky very contrast-y.
            recipe.DeepTop = StarfieldBakeRules.Scaled(recipe.NebulaRamp0, StarfieldBakeRules.SkyTopScale);
            recipe.DeepBottom = StarfieldBakeRules.Scaled(recipe.NebulaRamp0, StarfieldBakeRules.SkyBottomScale);

            recipe.LaneScale = stream.Range(StarfieldBakeRules.LaneScaleMin, StarfieldBakeRules.LaneScaleMax);
            recipe.LaneDepth = stream.Range(StarfieldBakeRules.LaneDepthMin, StarfieldBakeRules.LaneDepthMax);
            recipe.CavityCount = stream.IntRange(StarfieldBakeRules.CavityCountMin, StarfieldBakeRules.CavityCountMax);
            recipe.CavityRadius = stream.Range(StarfieldBakeRules.CavityRadiusMin, StarfieldBakeRules.CavityRadiusMax);
            recipe.CavityWobble = stream.Range(StarfieldBakeRules.CavityWobbleMin, StarfieldBakeRules.CavityWobbleMax);
            recipe.CavityCore = stream.Range(StarfieldBakeRules.CavityCoreMin, StarfieldBakeRules.CavityCoreMax);
            recipe.CavityRim = stream.Range(StarfieldBakeRules.CavityRimMin, StarfieldBakeRules.CavityRimMax);
            recipe.CavityRimColor = StarfieldBakeRules.CavityRimColors[stream.IntRange(0, StarfieldBakeRules.CavityRimColorCount - 1)];
            // The veil's hue drift needs two families in one sky, and the veil's own hue rolls
            // across every family the pool carries — warm, crimson, violet, magenta, and blue — so
            // a seed's veil never locks to red. Tint B still draws from the violet and magenta
            // entries and tint C from either, so a seed never draws three tints of one family and
            // the drift reads across the strip.
            recipe.SecondaryTint = StarfieldBakeRules.SecondaryTints[stream.IntRange(0, StarfieldBakeRules.SecondaryTintCount - 1)];
            recipe.SecondaryTintB = StarfieldBakeRules.SecondaryTints[stream.IntRange(3, 4)];
            recipe.SecondaryTintC = StarfieldBakeRules.SecondaryTints[stream.IntRange(0, StarfieldBakeRules.SecondaryTintCount - 1)];
            recipe.SecondaryCloud = stream.Range(StarfieldBakeRules.SecondaryCloudMin, StarfieldBakeRules.SecondaryCloudMax);
            recipe.SecondaryBandThin = stream.Range(StarfieldBakeRules.SecondaryBandThinMin, StarfieldBakeRules.SecondaryBandThinMax);
            recipe.ClusterCount = stream.IntRange(StarfieldBakeRules.ClusterCountMin, StarfieldBakeRules.ClusterCountMax);
            recipe.ClusterBoost = stream.Range(StarfieldBakeRules.ClusterBoostMin, StarfieldBakeRules.ClusterBoostMax);

            recipe.GalaxyCount = stream.IntRange(StarfieldBakeRules.GalaxyCountMin, StarfieldBakeRules.GalaxyCountMax);
            recipe.GalaxyCore = StarfieldBakeRules.GalaxyCores[stream.IntRange(0, StarfieldBakeRules.GalaxyCoreCount - 1)];
            recipe.GalaxyHalo = StarfieldBakeRules.GalaxyHalos[stream.IntRange(0, StarfieldBakeRules.GalaxyHaloCount - 1)];
            recipe.GalaxyCoreB = StarfieldBakeRules.GalaxyCores[stream.IntRange(0, StarfieldBakeRules.GalaxyCoreCount - 1)];
            recipe.GalaxyHaloB = StarfieldBakeRules.GalaxyHalos[stream.IntRange(0, StarfieldBakeRules.GalaxyHaloCount - 1)];

            recipe.StarDensity = stream.Range(StarfieldBakeRules.StarDensityMin, StarfieldBakeRules.StarDensityMax);
            recipe.StarEdgeDark = stream.Range(StarfieldBakeRules.StarEdgeDarkMin, StarfieldBakeRules.StarEdgeDarkMax);
            recipe.HeroFraction = stream.Range(StarfieldBakeRules.HeroFractionMin, StarfieldBakeRules.HeroFractionMax);
            recipe.StarCool = Color.HSVToRGB(
                stream.Range(ranges.StarCoolHueMin, ranges.StarCoolHueMax),
                stream.Range(ranges.StarCoolSaturationMin, ranges.StarCoolSaturationMax), 1f);
            recipe.StarWarm = Color.HSVToRGB(
                stream.Range(ranges.StarWarmHueMin, ranges.StarWarmHueMax),
                stream.Range(ranges.StarWarmSaturationMin, ranges.StarWarmSaturationMax), 1f);

            recipe.Exposure = stream.Range(StarfieldBakeRules.ExposureMin, StarfieldBakeRules.ExposureMax);
            // The posterize draw left: a posterize count merged the sky's fine steps into plateaus,
            // and a gamut read of one seed counted three chunky bands while its neighbour drew none
            // and read as a gentle field. The shader's knob stays, off by default, for a look that
            // wants the coarse snap.
            recipe.PaletteBands = 0;

            // The BG13 draws ride the end of the stream, so every number the earlier stages draw
            // keeps its meaning across the cache bump.
            recipe.NebulaEdgeWarp = stream.Range(StarfieldBakeRules.NebulaEdgeWarpMin, StarfieldBakeRules.NebulaEdgeWarpMax);
            recipe.NebulaTempSplit = stream.Range(StarfieldBakeRules.NebulaTempSplitMin, StarfieldBakeRules.NebulaTempSplitMax);
            recipe.CavityCarve = stream.Range(StarfieldBakeRules.CavityCarveMin, StarfieldBakeRules.CavityCarveMax);
            recipe.CavityShock = stream.Range(StarfieldBakeRules.CavityShockMin, StarfieldBakeRules.CavityShockMax);
            recipe.DustQuant = stream.IntRange(StarfieldBakeRules.DustQuantMin, StarfieldBakeRules.DustQuantMax);
            return recipe;
        }

        /// <summary>Write this pass's numbers onto a bake material, with the target size the
        /// lattices wrap at.</summary>
        public void WriteToMaterial(Material material, int2 fieldDims)
        {
            material.SetVector(FieldDimsId, new Vector4(fieldDims.x, fieldDims.y, 0f, 0f));
            // The seed crosses as a whole number. The bake shader reads it in lattice arithmetic and as
            // the salt of an integer hash, and a float carries 24 bits of mantissa: a seed past 16.7
            // million, and any seed multiplied by a lattice index inside the shader, loses its fine bits
            // there. The seed range tops at 999999, so the integer form carries it exactly.
            material.SetInt(SeedId, Seed);
            material.SetColor(DeepTopId, DeepTop);
            material.SetColor(DeepBottomId, DeepBottom);
            material.SetFloat(GradientBandsId, GradientBands);
            material.SetFloat(NebulaAngleId, NebulaAngleDegrees);
            material.SetFloat(NebulaWaveAmpId, NebulaWaveAmplitudePixels);
            material.SetFloat(NebulaWaveAmp2Id, NebulaWaveSecondAmplitudePixels);
            material.SetFloat(NebulaOffsetId, NebulaOffsetPixels);
            material.SetFloat(NebulaWidthId, NebulaWidthPixels);
            material.SetFloat(NebulaScaleId, NebulaScale * NebulaFilamentScale);
            material.SetFloat(NebulaRidgeMixId, NebulaRidgeMix);
            material.SetFloat(NebulaDustScaleId, NebulaDustScale);
            material.SetFloat(NebulaWarpId, NebulaWarpPixels);
            material.SetFloat(NebulaEdgeWarpId, NebulaEdgeWarp);
            material.SetFloat(NebulaTempSplitId, NebulaTempSplit);
            material.SetFloat(NebulaFloorId, NebulaFloor);
            material.SetFloat(NebulaContrastId, NebulaContrast);
            material.SetFloat(NebulaBandsId, NebulaBands);
            material.SetFloat(NebulaCoverId, NebulaCover);
            material.SetColor(NebulaRamp0Id, NebulaRamp0);
            material.SetColor(NebulaRamp1Id, NebulaRamp1);
            material.SetColor(NebulaRamp2Id, NebulaRamp2);
            material.SetColor(NebulaRamp3Id, NebulaRamp3);
            material.SetColor(NebulaRamp4Id, NebulaRamp4);
            material.SetColor(NebulaRamp5Id, NebulaRamp5);
            material.SetColor(NebulaRamp6Id, NebulaRamp6);
            material.SetColor(NebulaRamp7Id, NebulaRamp7);
            material.SetColor(DustTintId, DustTint);
            material.SetFloat(LaneScaleId, LaneScale);
            material.SetFloat(LaneDepthId, LaneDepth);
            material.SetFloat(DustQuantId, DustQuant);
            material.SetFloat(CavityCountId, CavityCount);
            material.SetFloat(CavityRadiusId, CavityRadius);
            material.SetFloat(CavityWobbleId, CavityWobble);
            material.SetFloat(CavityCarveId, CavityCarve);
            material.SetFloat(CavityShockId, CavityShock);
            material.SetFloat(CavityCoreId, CavityCore);
            material.SetFloat(CavityRimId, CavityRim);
            material.SetColor(CavityRimColorId, CavityRimColor);
            material.SetColor(SecondaryTintId, SecondaryTint);
            material.SetColor(SecondaryTintBId, SecondaryTintB);
            material.SetColor(SecondaryTintCId, SecondaryTintC);
            material.SetFloat(SecondaryCloudId, SecondaryCloud);
            material.SetFloat(SecondaryBandThinId, SecondaryBandThin);
            material.SetFloat(ClusterCountId, ClusterCount);
            material.SetFloat(ClusterBoostId, ClusterBoost);
            material.SetFloat(StarSizeMixId, StarSizeMix);
            material.SetFloat(StarEdgeDarkId, StarEdgeDark);
            material.SetFloat(HeroFractionId, HeroFraction);
            material.SetFloat(GalaxyCountId, GalaxyCount);
            material.SetColor(GalaxyCoreId, GalaxyCore);
            material.SetColor(GalaxyHaloId, GalaxyHalo);
            material.SetColor(GalaxyCoreBId, GalaxyCoreB);
            material.SetColor(GalaxyHaloBId, GalaxyHaloB);
            material.SetFloat(StarStrengthId, StarStrength);
            material.SetFloat(StarDensityId, StarDensity);

            material.SetColor(StarCoolId, StarCool);
            material.SetColor(StarWarmId, StarWarm);
            material.SetFloat(ExposureId, Exposure);
            material.SetFloat(PaletteBandsId, PaletteBands);
        }
    }

    /// <summary>
    /// <summary>
    /// The color draws a seed makes, each as a min and a max the draw runs inside. A caller authors
    /// these to state a color family — warm stars — and every seed keeps drawing its own picture
    /// inside that family. The seed's draw order is fixed, so the layout numbers a seed names stay
    /// the same when only the color ranges move. The sky is not among these draws: it follows the
    /// nebula family, the ramp's edge color darkened.
    ///
    /// <see cref="FromRules"/> answers the ranges the rules table ships, so a caller that names nothing
    /// draws exactly what the table draws today. Hue, saturation, and value all run 0 to 1, the same
    /// order <c>Color.HSVToRGB</c> reads. The nebula is not among these draws: its color walks a ramp
    /// of palette stops the seed picks a family from, so the band stays inside one ENDESGA-64 family.
    /// </summary>
    [Serializable]
    public struct StarfieldBakeColorRanges
    {
        public float StarCoolHueMin, StarCoolHueMax;
        public float StarCoolSaturationMin, StarCoolSaturationMax;
        public float StarWarmHueMin, StarWarmHueMax;
        public float StarWarmSaturationMin, StarWarmSaturationMax;

        /// <summary>The ranges the rules table ships. A caller that passes these answers the bake the
        /// rules table produces, field for field.</summary>
        public static StarfieldBakeColorRanges FromRules()
        {
            return new StarfieldBakeColorRanges
            {

                StarCoolHueMin = StarfieldBakeRules.StarCoolHueMin,
                StarCoolHueMax = StarfieldBakeRules.StarCoolHueMax,
                StarCoolSaturationMin = StarfieldBakeRules.StarCoolSaturationMin,
                StarCoolSaturationMax = StarfieldBakeRules.StarCoolSaturationMax,
                StarWarmHueMin = StarfieldBakeRules.StarWarmHueMin,
                StarWarmHueMax = StarfieldBakeRules.StarWarmHueMax,
                StarWarmSaturationMin = StarfieldBakeRules.StarWarmSaturationMin,
                StarWarmSaturationMax = StarfieldBakeRules.StarWarmSaturationMax
            };
        }
    }

    /// The authored ranges the seed-to-parameter table draws inside, and the constants the nadir
    /// variant applies. Every range here names a range the bake shader declares for the same
    /// property, so a derived value never lands on a number the shader does not declare.
    ///
    /// The seed range is stated on purpose. The seed reaches the shader as a float, and a float
    /// carries whole-number precision to 2^24, so the table caps the seed below that number. A seed
    /// above the cap is clamped, and a clamp is the report a caller reads.
    /// </summary>
    public static class StarfieldBakeRules
    {
        public const int SeedMin = 0;
        public const int SeedMax = 999_999;

        // The sky follows the nebula family: the ramp's edge color darkened by these scales into the
        // deep-space pair, so the band sits on a sky of its own hue.
        // The span is wide enough that the gradient line crosses several palette swatches even on a
        // dark family: the viewport's nearest-swatch snap collapses steps that sit close together,
        // and a narrow span left the dark families with a handful of visible bands.
        public const float SkyTopScale = 0.34f, SkyBottomScale = 0.10f;

        // The band count draws inside a tight range: a person gamut counted five bands on one seed
        // and twenty on another, and the spread read as a discrepancy rather than as variation.
        public const int GradientBandsMin = 12, GradientBandsMax = 16;

        // The phase of the spine wave, in degrees: a full turn, so the wave's sway reads at every
        // position around the strip.
        public const float NebulaAngleMin = 0f, NebulaAngleMax = 360f;
        public const float NebulaOffsetFractionMin = -0.18f, NebulaOffsetFractionMax = 0.18f;
        public const float NebulaWidthFractionMin = 0.14f, NebulaWidthFractionMax = 0.42f;
        public const float NebulaScaleMin = 0.045f, NebulaScaleMax = 0.09f;
        public const float NebulaRidgeMixMin = 0.35f, NebulaRidgeMixMax = 0.65f;
        public const float NebulaFilamentScaleMin = 0.35f, NebulaFilamentScaleMax = 0.60f;
        public const float NebulaDustScaleMin = 0.45f, NebulaDustScaleMax = 0.80f;
        public const float NebulaWarpMin = 4f, NebulaWarpMax = 14f;
        // The band edge wander in field pixels: wide enough that the borders visibly snake, narrow
        // enough that the band keeps its read against the sky.
        public const float NebulaEdgeWarpMin = 20f, NebulaEdgeWarpMax = 70f;
        // The temperature split: cold regions stop short of the ramp's bright stops, hot regions
        // run the full walk.
        public const float NebulaTempSplitMin = 0.35f, NebulaTempSplitMax = 0.85f;
        public const float NebulaFloorMin = 0.20f, NebulaFloorMax = 0.38f;
        public const float NebulaContrastMin = 1.8f, NebulaContrastMax = 3.4f;
        public const int NebulaBandsMin = 4, NebulaBandsMax = 8;
        public const float NebulaCoverMin = 0.55f, NebulaCoverMax = 0.90f;

        // The nebula color walks a ramp of palette stops. The seed picks one family, and every
        // stop is an ENDESGA-64 entry, so the band flows inside one palette family instead of
        // drawing a hue of its own. The families run dense edge to bright core, and stop 0 is a
        // deep but visible tone: a near-black stop 0 reads as thin outlines on a dark sky rather
        // than as a band, which a picture read of one seed called out.
        public const int NebulaFamilyCount = 4;
        public static readonly Color[][] NebulaFamilies = new Color[][]
        {
            new Color[] { Hex(0x3b1443), Hex(0x622461), Hex(0x93388f), Hex(0xca52c9), Hex(0xf389f5), Hex(0xfdd2ed), Hex(0xc7cfdd), Hex(0x94fdff) },
            new Color[] { Hex(0x00396d), Hex(0x0069aa), Hex(0x0098dc), Hex(0x00cdf9), Hex(0x94fdff), Hex(0xc7cfdd), Hex(0xf6ca9f), Hex(0xffc825) },
            new Color[] { Hex(0x0069aa), Hex(0x0098dc), Hex(0x94fdff), Hex(0xc7cfdd), Hex(0xf9e6cf), Hex(0xedab50), Hex(0xe07438), Hex(0xbf6f4a) },
            new Color[] { Hex(0x571c27), Hex(0x891e2b), Hex(0xc42430), Hex(0xea323c), Hex(0xf5555d), Hex(0xf68187), Hex(0xf6ca9f), Hex(0xf9e6cf) },
        };

        // The warm umber silhouettes the dust lanes tint toward.
        public const int DustTintCount = 3;
        public static readonly Color[] DustTints = new Color[] { Hex(0x391f21), Hex(0x5d2c28), Hex(0x8a4836) };

        static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);
        }

        // The spine wave's amplitudes as fractions of the cell height, the unit the band widths read.
        public const float NebulaWaveAmplitudeFractionMin = 0.06f, NebulaWaveAmplitudeFractionMax = 0.20f;
        public const float NebulaWaveSecondAmplitudeFractionMin = 0.01f, NebulaWaveSecondAmplitudeFractionMax = 0.05f;

        public const float LaneScaleMin = 0.035f, LaneScaleMax = 0.07f;
        public const float LaneDepthMin = 0.35f, LaneDepthMax = 0.75f;
        // The dust quantization plateaus: enough steps to read as stepped tones, few enough that
        // each plateau stays a readable slab.
        public const int DustQuantMin = 3, DustQuantMax = 6;

        // The ionization cavities: one to three pockets per strip, and the warm ionization colors
        // the rim steps in, drawn from the plan's warm ramp entries.
        public const int CavityCountMin = 1, CavityCountMax = 3;
        public const float CavityRadiusMin = 0.16f, CavityRadiusMax = 0.30f;
        public const float CavityWobbleMin = 0.35f, CavityWobbleMax = 0.65f;
        // The density carve and the shock asymmetry: the carve runs deep enough to break the wall
        // out of a circle, and the shock runs strong enough to read at a glance without tearing
        // the ring apart.
        public const float CavityCarveMin = 0.35f, CavityCarveMax = 0.80f;
        public const float CavityShockMin = 0.30f, CavityShockMax = 0.85f;
        public const float CavityCoreMin = 0.50f, CavityCoreMax = 0.80f;
        public const float CavityRimMin = 0.60f, CavityRimMax = 0.90f;
        public const int CavityRimColorCount = 4;
        public static readonly Color[] CavityRimColors = new Color[]
        {
            Hex(0x891e2b), Hex(0xe07438), Hex(0xe69c69), Hex(0xc85086),
        };

        // The BG11c feature colors: the secondary veil's three tints, and the galaxy cores and
        // halos the plan names.
        public const int SecondaryTintCount = 8;
        public static readonly Color[] SecondaryTints = new Color[]
        {
            Hex(0x571c27), Hex(0xc42430), Hex(0xf5555d), Hex(0x3b1443), Hex(0x93388f),
            Hex(0x16324f), Hex(0x2a7fa8), Hex(0x6a3fb5),
        };
        public const float SecondaryCloudMin = 0.08f, SecondaryCloudMax = 0.18f;
        public const float SecondaryBandThinMin = 0.60f, SecondaryBandThinMax = 0.95f;
        public const int ClusterCountMin = 3, ClusterCountMax = 6;
        public const float ClusterBoostMin = 0.60f, ClusterBoostMax = 1.20f;
        // The star pixel scheme: the size-mix knob scales the fraction of bigger shapes, each band
        // fades to a darker color, and a fraction of the field carries the hero shapes.
        public const float StarSizeMixMin = 0f, StarSizeMixMax = 2f;
        public const float StarEdgeDarkMin = 0.15f, StarEdgeDarkMax = 0.40f;
        public const float HeroFractionMin = 0.15f, HeroFractionMax = 0.35f;
        public const int GalaxyCountMin = 10, GalaxyCountMax = 16;
        public const int GalaxyCoreCount = 4;
        public static readonly Color[] GalaxyCores = new Color[]
        {
            Hex(0xf9e6cf), Hex(0xc7cfdd), Hex(0x94fdff), Hex(0xf6ca9f),
        };
        public const int GalaxyHaloCount = 4;
        public static readonly Color[] GalaxyHalos = new Color[]
        {
            Hex(0x0069aa), Hex(0x0098dc), Hex(0x93388f), Hex(0xe07438),
        };

        public const float StarDensityMin = 0.55f, StarDensityMax = 0.90f;

        public const float StarCoolHueMin = 0.52f, StarCoolHueMax = 0.60f;
        public const float StarCoolSaturationMin = 0.35f, StarCoolSaturationMax = 0.60f;
        public const float StarWarmHueMin = 0.03f, StarWarmHueMax = 0.12f;
        public const float StarWarmSaturationMin = 0.25f, StarWarmSaturationMax = 0.50f;

        public const float ExposureMin = 0.90f, ExposureMax = 1.15f;

        public const float NadirStarStrength = 0f;
        public const float NadirWidthScale = 1.7f;
        public const float NadirCoverScale = 0.8f;
        public const float NadirContrastScale = 0.45f;
        public const float NadirWarpScale = 1.3f;
        public const float NadirScaleScale = 0.6f;
        public const int NadirGradientDivisor = 2;
        public const float NadirDeepScale = 0.7f;
        public const float NadirExposureScale = 0.85f;

        /// <summary>Fold a seed into the authored range, so a caller cannot hand a value the float
        /// precision of the shader's seed uniform cannot carry.</summary>
        public static int ClampSeed(int seed)
        {
            if (seed < SeedMin)
            {
                return SeedMin;
            }

            if (seed > SeedMax)
            {
                return SeedMax;
            }

            return seed;
        }

        /// <summary>True when every derived number sits inside the window the bake shader declares
        /// for its property. A number outside that window is a parameter the shader's own Range
        /// declaration does not name.</summary>
        public static bool InsideShaderWindow(in StarfieldBakeRecipe recipe)
        {
            return InRange(recipe.GradientBands, StarfieldBakeShaderRanges.GradientBandsMin, StarfieldBakeShaderRanges.GradientBandsMax)
                && InRange(recipe.NebulaAngleDegrees, StarfieldBakeShaderRanges.NebulaAngleMin, StarfieldBakeShaderRanges.NebulaAngleMax)
                && InRange(recipe.NebulaWaveAmplitudePixels, StarfieldBakeShaderRanges.NebulaWaveAmplitudeMin, StarfieldBakeShaderRanges.NebulaWaveAmplitudeMax)
                && InRange(recipe.NebulaWaveSecondAmplitudePixels, StarfieldBakeShaderRanges.NebulaWaveSecondAmplitudeMin, StarfieldBakeShaderRanges.NebulaWaveSecondAmplitudeMax)
                && InRange(recipe.NebulaRidgeMix, StarfieldBakeShaderRanges.NebulaRidgeMixShaderMin, StarfieldBakeShaderRanges.NebulaRidgeMixShaderMax)
                && InRange(recipe.NebulaDustScale, StarfieldBakeShaderRanges.NebulaDustScaleShaderMin, StarfieldBakeShaderRanges.NebulaDustScaleShaderMax)
                && InRange(recipe.CavityCount, StarfieldBakeShaderRanges.CavityCountMin, StarfieldBakeShaderRanges.CavityCountMax)
                && InRange(recipe.CavityRadius, StarfieldBakeShaderRanges.CavityRadiusMin, StarfieldBakeShaderRanges.CavityRadiusMax)
                && InRange(recipe.CavityWobble, StarfieldBakeShaderRanges.CavityWobbleMin, StarfieldBakeShaderRanges.CavityWobbleMax)
                && InRange(recipe.CavityCore, StarfieldBakeShaderRanges.CavityCoreMin, StarfieldBakeShaderRanges.CavityCoreMax)
                && InRange(recipe.CavityRim, StarfieldBakeShaderRanges.CavityRimMin, StarfieldBakeShaderRanges.CavityRimMax)
                && InRange(recipe.SecondaryCloud, StarfieldBakeShaderRanges.SecondaryCloudMin, StarfieldBakeShaderRanges.SecondaryCloudMax)
                && InRange(recipe.SecondaryBandThin, StarfieldBakeShaderRanges.SecondaryBandThinMin, StarfieldBakeShaderRanges.SecondaryBandThinMax)
                && InRange(recipe.ClusterCount, StarfieldBakeShaderRanges.ClusterCountMin, StarfieldBakeShaderRanges.ClusterCountMax)
                && InRange(recipe.ClusterBoost, StarfieldBakeShaderRanges.ClusterBoostMin, StarfieldBakeShaderRanges.ClusterBoostMax)
                && InRange(recipe.StarSizeMix, StarfieldBakeShaderRanges.StarSizeMixMin, StarfieldBakeShaderRanges.StarSizeMixMax)
                && InRange(recipe.StarEdgeDark, StarfieldBakeShaderRanges.StarEdgeDarkMin, StarfieldBakeShaderRanges.StarEdgeDarkMax)
                && InRange(recipe.HeroFraction, StarfieldBakeShaderRanges.HeroFractionMin, StarfieldBakeShaderRanges.HeroFractionMax)
                && InRange(recipe.GalaxyCount, StarfieldBakeShaderRanges.GalaxyCountMin, StarfieldBakeShaderRanges.GalaxyCountMax)
                && InRange(recipe.NebulaFloor, StarfieldBakeShaderRanges.NebulaFloorMin, StarfieldBakeShaderRanges.NebulaFloorMax)
                && InRange(recipe.NebulaContrast, StarfieldBakeShaderRanges.NebulaContrastMin, StarfieldBakeShaderRanges.NebulaContrastMax)
                && InRange(recipe.NebulaBands, StarfieldBakeShaderRanges.NebulaBandsMin, StarfieldBakeShaderRanges.NebulaBandsMax)
                && InRange(recipe.NebulaCover, StarfieldBakeShaderRanges.NebulaCoverMin, StarfieldBakeShaderRanges.NebulaCoverMax)
                && InRange(recipe.NebulaEdgeWarp, StarfieldBakeShaderRanges.NebulaEdgeWarpShaderMin, StarfieldBakeShaderRanges.NebulaEdgeWarpShaderMax)
                && InRange(recipe.NebulaTempSplit, StarfieldBakeShaderRanges.NebulaTempSplitMin, StarfieldBakeShaderRanges.NebulaTempSplitMax)
                && InRange(recipe.DustQuant, StarfieldBakeShaderRanges.DustQuantMin, StarfieldBakeShaderRanges.DustQuantMax)
                && InRange(recipe.CavityCarve, StarfieldBakeShaderRanges.CavityCarveMin, StarfieldBakeShaderRanges.CavityCarveMax)
                && InRange(recipe.CavityShock, StarfieldBakeShaderRanges.CavityShockMin, StarfieldBakeShaderRanges.CavityShockMax)
                && InRange(recipe.LaneDepth, StarfieldBakeShaderRanges.LaneDepthMin, StarfieldBakeShaderRanges.LaneDepthMax)
                && InRange(recipe.StarStrength, StarfieldBakeShaderRanges.StarStrengthMin, StarfieldBakeShaderRanges.StarStrengthMax)
                && InRange(recipe.StarDensity, StarfieldBakeShaderRanges.StarDensityMin, StarfieldBakeShaderRanges.StarDensityMax)

                && InRange(recipe.Exposure, StarfieldBakeShaderRanges.ExposureMin, StarfieldBakeShaderRanges.ExposureMax)
                && InRange(recipe.PaletteBands, StarfieldBakeShaderRanges.PaletteBandsMin, StarfieldBakeShaderRanges.PaletteBandsMax);
        }

        /// <summary>True when every derived number sits inside the seed table's authored range for
        /// its kind. The nadir recipe is the strip recipe with the nadir scales applied, so its
        /// bounds are the authored bounds multiplied by the same scales. The nebula band colors run
        /// edge to mid to core in lightness, and the core stays under the authored ceiling: a band
        /// whose core is darker than its mid reads as a hole and not as a bright center.</summary>
        public static bool InsideSeedTable(in StarfieldBakeRecipe recipe)
        {
            return SeedTableFault(recipe).Length == 0;
        }

        /// <summary>The first seed-table rule a recipe breaks, as the field name and the number it
        /// reads, or an empty string when every rule holds. The report names the field, so a seed
        /// that draws a bad number says which field to retune. The nadir recipe is the strip recipe
        /// with the nadir scales applied, so its bounds are the authored bounds multiplied by the
        /// same scales. The nebula band colors run edge to mid to core in lightness, and the core
        /// stays under the authored ceiling: a band whose core is darker than its mid reads as a
        /// hole and not as a bright center.</summary>
        public static string SeedTableFault(in StarfieldBakeRecipe recipe)
        {
            bool nadir = recipe.StarStrength == NadirStarStrength;
            float widthScale = nadir ? NadirWidthScale : 1f;
            float coverScale = nadir ? NadirCoverScale : 1f;
            float contrastScale = nadir ? NadirContrastScale : 1f;
            float warpScale = nadir ? NadirWarpScale : 1f;
            float scaleScale = nadir ? NadirScaleScale : 1f;
            float exposureScale = nadir ? NadirExposureScale : 1f;
            int gradientMin = nadir ? math.min(GradientBandsMin, GradientBandsMin / NadirGradientDivisor) : GradientBandsMin;

            // Grayscale is the lightness read a color answers, and the three band colors share a
            // hue and a saturation, so their grayscale order is their authored value order.
            if (!InRange(recipe.Seed, SeedMin, SeedMax)) { return "seed " + recipe.Seed; }
            if (!InRange(recipe.GradientBands, gradientMin, GradientBandsMax)) { return "gradient bands " + recipe.GradientBands; }
            if (!InRange(recipe.NebulaAngleDegrees, NebulaAngleMin, NebulaAngleMax)) { return "spine wave phase " + recipe.NebulaAngleDegrees; }
            if (!InRange(recipe.NebulaWaveAmplitudePixels, NebulaWaveAmplitudeFractionMin * recipe.CellHeight, NebulaWaveAmplitudeFractionMax * recipe.CellHeight)) { return "spine wave amplitude " + recipe.NebulaWaveAmplitudePixels; }
            if (!InRange(recipe.NebulaWaveSecondAmplitudePixels, NebulaWaveSecondAmplitudeFractionMin * recipe.CellHeight, NebulaWaveSecondAmplitudeFractionMax * recipe.CellHeight)) { return "spine second harmonic " + recipe.NebulaWaveSecondAmplitudePixels; }
            if (!InRange(recipe.NebulaScale, NebulaScaleMin * scaleScale, NebulaScaleMax * scaleScale)) { return "nebula scale " + recipe.NebulaScale; }
            if (!InRange(recipe.NebulaRidgeMix, NebulaRidgeMixMin, NebulaRidgeMixMax)) { return "ridge mix " + recipe.NebulaRidgeMix; }
            if (!InRange(recipe.NebulaFilamentScale, NebulaFilamentScaleMin, NebulaFilamentScaleMax)) { return "filament scale " + recipe.NebulaFilamentScale; }
            if (!InRange(recipe.NebulaDustScale, NebulaDustScaleMin, NebulaDustScaleMax)) { return "dust scale " + recipe.NebulaDustScale; }
            if (!InRange(recipe.NebulaWarpPixels, NebulaWarpMin * warpScale, NebulaWarpMax * warpScale)) { return "nebula warp " + recipe.NebulaWarpPixels; }
            if (!InRange(recipe.NebulaEdgeWarp, NebulaEdgeWarpMin, NebulaEdgeWarpMax)) { return "nebula edge warp " + recipe.NebulaEdgeWarp; }
            if (!InRange(recipe.NebulaTempSplit, NebulaTempSplitMin, NebulaTempSplitMax)) { return "nebula temperature split " + recipe.NebulaTempSplit; }
            if (!InRange(recipe.NebulaFloor, NebulaFloorMin, NebulaFloorMax)) { return "nebula floor " + recipe.NebulaFloor; }
            if (!InRange(recipe.NebulaContrast, NebulaContrastMin * contrastScale, NebulaContrastMax * contrastScale)) { return "nebula contrast " + recipe.NebulaContrast; }
            if (!InRange(recipe.NebulaBands, NebulaBandsMin, NebulaBandsMax)) { return "nebula bands " + recipe.NebulaBands; }
            if (!InRange(recipe.NebulaCover, NebulaCoverMin * coverScale, NebulaCoverMax * coverScale)) { return "nebula cover " + recipe.NebulaCover; }
            if (!InRange(recipe.NebulaWidthPixels, NebulaWidthFractionMin * recipe.CellHeight * widthScale, NebulaWidthFractionMax * recipe.CellHeight * widthScale)) { return "nebula width " + recipe.NebulaWidthPixels; }
            if (!InRange(recipe.NebulaOffsetPixels, NebulaOffsetFractionMin * recipe.CellHeight, NebulaOffsetFractionMax * recipe.CellHeight)) { return "nebula offset " + recipe.NebulaOffsetPixels; }
            if (!InRange(recipe.LaneScale, LaneScaleMin, LaneScaleMax)) { return "lane scale " + recipe.LaneScale; }
            if (!InRange(recipe.LaneDepth, LaneDepthMin, LaneDepthMax)) { return "lane depth " + recipe.LaneDepth; }
            if (!InRange(recipe.DustQuant, DustQuantMin, DustQuantMax)) { return "dust quantize " + recipe.DustQuant; }
            if (!InRange(recipe.CavityCount, CavityCountMin, CavityCountMax)) { return "cavity count " + recipe.CavityCount; }
            if (!InRange(recipe.CavityRadius, CavityRadiusMin, CavityRadiusMax)) { return "cavity radius " + recipe.CavityRadius; }
            if (!InRange(recipe.CavityWobble, CavityWobbleMin, CavityWobbleMax)) { return "cavity wobble " + recipe.CavityWobble; }
            if (!InRange(recipe.CavityCarve, CavityCarveMin, CavityCarveMax)) { return "cavity carve " + recipe.CavityCarve; }
            if (!InRange(recipe.CavityShock, CavityShockMin, CavityShockMax)) { return "cavity shock " + recipe.CavityShock; }
            if (!InRange(recipe.CavityCore, CavityCoreMin, CavityCoreMax)) { return "cavity core " + recipe.CavityCore; }
            if (!InRange(recipe.CavityRim, CavityRimMin, CavityRimMax)) { return "cavity rim " + recipe.CavityRim; }
            if (!InRange(recipe.SecondaryCloud, SecondaryCloudMin, SecondaryCloudMax)) { return "secondary cloud " + recipe.SecondaryCloud; }
            if (!InRange(recipe.SecondaryBandThin, SecondaryBandThinMin, SecondaryBandThinMax)) { return "secondary band thin " + recipe.SecondaryBandThin; }
            if (!InRange(recipe.ClusterCount, ClusterCountMin, ClusterCountMax)) { return "cluster count " + recipe.ClusterCount; }
            if (!InRange(recipe.ClusterBoost, ClusterBoostMin, ClusterBoostMax)) { return "cluster boost " + recipe.ClusterBoost; }
            if (!InRange(recipe.StarSizeMix, StarSizeMixMin, StarSizeMixMax)) { return "star size mix " + recipe.StarSizeMix; }
            if (!InRange(recipe.StarEdgeDark, StarEdgeDarkMin, StarEdgeDarkMax)) { return "star edge dark " + recipe.StarEdgeDark; }
            if (!InRange(recipe.HeroFraction, HeroFractionMin, HeroFractionMax)) { return "hero fraction " + recipe.HeroFraction; }
            if (!InRange(recipe.GalaxyCount, GalaxyCountMin, GalaxyCountMax)) { return "galaxy count " + recipe.GalaxyCount; }
            if (!InRange(recipe.StarStrength, NadirStarStrength, 1f)) { return "star strength " + recipe.StarStrength; }
            if (!InRange(recipe.StarDensity, StarDensityMin, StarDensityMax)) { return "star density " + recipe.StarDensity; }

            if (!InRange(recipe.Exposure, ExposureMin * exposureScale, ExposureMax * exposureScale)) { return "exposure " + recipe.Exposure; }
            if (nadir && recipe.PaletteBands != 0) { return "nadir posterize " + recipe.PaletteBands; }
            if (recipe.PaletteBands != 0) { return "posterize bands " + recipe.PaletteBands; }
            if (!(recipe.NebulaRamp0.grayscale < recipe.NebulaRamp7.grayscale)) { return "nebula ramp order"; }
            return string.Empty;
        }

        /// <summary>Darken a color by a factor on its channels. The seed table builds every color
        /// from a hue, a saturation, and a value, so a channel-scaled color is the same hue and
        /// saturation at a lower value.</summary>
        public static Color Scaled(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, 1f);
        }

        static bool InRange(float value, float min, float max)
        {
            return value >= min - 0.0001f && value <= max + 0.0001f;
        }
    }

    /// <summary>
    /// The windows the bake shader declares for the numeric properties a recipe writes. The seed
    /// table draws inside its own authored ranges, and every one of them sits inside the window
    /// named here, so a derived parameter never lands on a number the shader does not declare.
    /// A property the shader declares as a plain float carries no window and is not listed.
    /// </summary>
    public static class StarfieldBakeShaderRanges
    {
        public const float GradientBandsMin = 2f, GradientBandsMax = 32f;
        public const float NebulaAngleMin = 0f, NebulaAngleMax = 360f;
        public const float NebulaRidgeMixShaderMin = 0f, NebulaRidgeMixShaderMax = 1f;
        public const float NebulaDustScaleShaderMin = 0.2f, NebulaDustScaleShaderMax = 1.5f;
        public const float CavityCountMin = 0f, CavityCountMax = 3f;
        public const float CavityRadiusMin = 0.08f, CavityRadiusMax = 0.4f;
        public const float CavityWobbleMin = 0f, CavityWobbleMax = 1f;
        public const float CavityCarveMin = 0f, CavityCarveMax = 1f;
        public const float CavityShockMin = 0f, CavityShockMax = 1f;
        public const float CavityCoreMin = 0f, CavityCoreMax = 1f;
        public const float CavityRimMin = 0f, CavityRimMax = 1f;
        public const float SecondaryCloudMin = 0f, SecondaryCloudMax = 1f;
        public const float SecondaryBandThinMin = 0f, SecondaryBandThinMax = 1f;
        public const float ClusterCountMin = 0f, ClusterCountMax = 6f;
        public const float ClusterBoostMin = 0f, ClusterBoostMax = 2f;
        public const float StarSizeMixMin = 0f, StarSizeMixMax = 2f;
        public const float StarEdgeDarkMin = 0f, StarEdgeDarkMax = 1f;
        public const float HeroFractionMin = 0f, HeroFractionMax = 1f;
        public const float GalaxyCountMin = 0f, GalaxyCountMax = 18f;
        public const float NebulaWaveAmplitudeMin = 0f, NebulaWaveAmplitudeMax = 240f;
        public const float NebulaWaveSecondAmplitudeMin = 0f, NebulaWaveSecondAmplitudeMax = 120f;
        public const float NebulaFloorMin = 0f, NebulaFloorMax = 0.9f;
        public const float NebulaContrastMin = 0.5f, NebulaContrastMax = 6f;
        public const float NebulaBandsMin = 2f, NebulaBandsMax = 32f;
        public const float NebulaCoverMin = 0f, NebulaCoverMax = 1f;
        public const float NebulaEdgeWarpShaderMin = 0f, NebulaEdgeWarpShaderMax = 120f;
        public const float NebulaTempSplitMin = 0f, NebulaTempSplitMax = 1f;
        public const float DustQuantMin = 0f, DustQuantMax = 8f;
        public const float LaneDepthMin = 0f, LaneDepthMax = 1f;
        public const float StarStrengthMin = 0f, StarStrengthMax = 1f;
        public const float StarDensityMin = 0f, StarDensityMax = 1f;

        public const float ExposureMin = 0f, ExposureMax = 4f;
        public const float PaletteBandsMin = 0f, PaletteBandsMax = 64f;
    }

    /// <summary>
    /// The seed stream: a SplitMix64 generator over the seed, so one seed replays one draw order.
    /// Each call advances the stream, and the stream carries no Unity state, so a derived recipe
    /// depends on nothing but its seed.
    /// </summary>
    struct SeedStream
    {
        ulong state;

        public SeedStream(int seed)
        {
            state = (ulong)(uint)seed + 0x9E3779B97F4A7C15UL;
        }

        public ulong Next()
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>A value in [min, max], drawn from 24 bits so the result sits inside a float
        /// exactly and replays identically.</summary>
        public float Range(float min, float max)
        {
            float unit = (Next() >> 40) / 16777216f;
            return min + (max - min) * unit;
        }

        /// <summary>A whole number in [min, max], inclusive.</summary>
        public int IntRange(int min, int max)
        {
            ulong span = (ulong)(max - min + 1);
            return min + (int)(Next() % span);
        }
    }
}
