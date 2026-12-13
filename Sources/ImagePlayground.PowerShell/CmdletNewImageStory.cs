using System.Collections.Generic;
using System.IO;
using System.Management.Automation;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChartForgeX;
using ChartForgeX.Stories;
using ChartForgeX.Themes;
using ChartForgeX.Raster;
using ChartForgeX.Interactivity.Html;
using ImagePlayground.PowerShell.Stories;
using OfficeIMO.Drawing;

namespace ImagePlayground.PowerShell;

/// <summary>Creates a generic source-to-result visual story from resolved scenes and declared outcomes.</summary>
/// <para>The cmdlet never executes displayed code. Callers or trusted build tooling capture real outputs first, then pass the resolved source, transcript, and media into the story.</para>
/// <example>
///   <summary>Show PowerShell source and the chart it produced</summary>
///   <prefix>PS&gt; </prefix>
///   <code>$source = ConvertTo-ImageStorySource -Text $code -Language PowerShell
/// $codePanel = New-ImageStoryPanel -Id source -Source $source -Title 'PowerShell'
/// $chartPanel = New-ImageStoryPanel -Id chart -MediaPath .\chart.png -AccessibleText 'Weekly builds chart' -Title 'Result'
/// $scenes = @(
///   New-ImageStoryScene -Id source -Title 'Write the script' -Panels $codePanel
///   New-ImageStoryScene -Id result -Title 'See the chart' -Layout Split -Panels @($codePanel, $chartPanel)
/// )
/// $outcome = New-ImageStoryOutcome -Id chart-created -Label 'The chart is visible' -PanelId chart
/// New-ImageStory -Title 'Chart in five lines' -Scenes $scenes -Outcomes $outcome -FilePath .\chart-story.gif</code>
///   <para>Produces a portable animated story whose final scene contains the promised chart.</para>
/// </example>
[Cmdlet(VerbsCommon.New, "ImageStory", DefaultParameterSetName = PartsSet)]
[OutputType(typeof(VisualStory))]
public sealed partial class NewImageStoryCmdlet : PSCmdlet {
    private const string PartsSet = "Parts";
    private const string StorySet = "Story";
    private readonly List<VisualStory> _stories = new();

    /// <summary>Native resolved ChartForgeX visual story.</summary>
    [Parameter(Mandatory = true, ValueFromPipeline = true, ParameterSetName = StorySet)]
    public VisualStory? Story { get; set; }

    /// <summary>Story title.</summary>
    [Parameter(Mandatory = true, ParameterSetName = PartsSet)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Accessible story description.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Resolved scenes in display order.</summary>
    [Parameter(Mandatory = true, ParameterSetName = PartsSet)]
    public ImageStorySceneSpec[] Scenes { get; set; } = System.Array.Empty<ImageStorySceneSpec>();

    /// <summary>Outcomes that the completed scene must reveal.</summary>
    [Parameter(Mandatory = true, ParameterSetName = PartsSet)]
    public ImageStoryOutcomeSpec[] Outcomes { get; set; } = System.Array.Empty<ImageStoryOutcomeSpec>();

    /// <summary>Logical output width.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    [ValidateRange(480, 3840)]
    public int Width { get; set; } = 1200;

    /// <summary>Logical output height.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    [ValidateRange(320, 2160)]
    public int Height { get; set; } = 675;

    /// <summary>Optional shared immutable theme. Authored stories use Graphite with dark appearance by default.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    public VisualTheme? Theme { get; set; }

    /// <summary>Light or dark appearance for an authored story.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    public ImageThemeMode ThemeMode { get; set; } = ImageThemeMode.Dark;

    /// <summary>Optional story-specific window, desktop gradient, and syntax treatments.</summary>
    [Parameter(ParameterSetName = PartsSet)]
    public VisualStoryStyleOptions? Style { get; set; }

    /// <summary>Output path. Supports SVG, HTML, PNG, GIF, APNG, and TXT.</summary>
    [Parameter(Mandatory = true)]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>Optional directory that receives a portable PowerForge-compatible story bundle and manifest.</summary>
    [Parameter]
    public string? BundlePath { get; set; }

    /// <summary>Formats emitted into BundlePath. The completed PNG is always included.</summary>
    [Parameter]
    [ValidateSet("Svg", "Html", "Png", "Gif", "Apng", "Transcript")]
    public string[] BundleFormats { get; set; } = new[] { "Svg", "Png", "Gif", "Transcript" };

    /// <summary>Optional capture time recorded in the portable bundle. Omit it for deterministic bundle manifests.</summary>
    [Parameter]
    public System.DateTimeOffset? CapturedAtUtc { get; set; }

    /// <summary>Frame rate shared by animated SVG, HTML, GIF and APNG output.</summary>
    [Parameter]
    [ValidateRange(2, 60)]
    public int FramesPerSecond { get; set; } = 6;

    /// <summary>Completed-scene hold shared by all animated formats.</summary>
    [Parameter]
    [PSDefaultValue(Value = 1.5, Help = "1.5")]
    [ValidateRange(0, 10)]
    public double EndHoldSeconds { get; set; } = 1.5;

    /// <summary>Cross-fade duration between scenes.</summary>
    [Parameter]
    [PSDefaultValue(Value = 0.24, Help = "0.24")]
    [ValidateRange(0, 1)]
    public double TransitionSeconds { get; set; } = 0.24;

    /// <summary>Pixel density multiplier for animated SVG, HTML, GIF and APNG output.</summary>
    [Parameter]
    [ValidateRange(1, 4)]
    public int AnimationScale { get; set; } = 1;

    /// <summary>Maximum animated frame budget.</summary>
    [Parameter]
    [ValidateRange(2, 3600)]
    public int MaximumFrames { get; set; } = 240;

    /// <summary>Produce one play in every animated format. Equivalent to PlayCount 1.</summary>
    [Parameter]
    public SwitchParameter NoLoop { get; set; }

    /// <summary>Total plays for all animated formats. Zero repeats indefinitely.</summary>
    [Parameter]
    [ValidateRange(0, 65536)]
    public int PlayCount { get; set; }

    /// <summary>Add browser playback controls to HTML output and HTML bundle artifacts.</summary>
    [Parameter]
    public SwitchParameter Player { get; set; }

    /// <summary>Open the generated story after creation.</summary>
    [Parameter]
    public SwitchParameter Show { get; set; }

    /// <summary>Write the resolved native story to the pipeline.</summary>
    [Parameter]
    public SwitchParameter PassThru { get; set; }

    /// <inheritdoc />
    protected override void ProcessRecord() {
        if (Story != null) _stories.Add(Story);
    }

    /// <inheritdoc />
    protected override void EndProcessing() {
        var output = PowerShellPathResolver.ResolveFileSystemPath(this, FilePath);
        var extension = Path.GetExtension(output);
        ValidateExtension(extension, output);
        PowerShellPathResolver.ValidateFileDestination(output, nameof(FilePath), nameof(FilePath));
        var bundle = string.IsNullOrWhiteSpace(BundlePath)
            ? null
            : PowerShellPathResolver.ResolveFileSystemPath(this, BundlePath!);
        if (bundle != null && IsSameAsOrNestedBelowFilePath(output, bundle)) {
            throw new PSArgumentException(
                "FilePath and BundlePath must not resolve to the same path or place BundlePath nested beneath FilePath.",
                nameof(BundlePath));
        }
        if (bundle != null) PowerShellPathResolver.ValidateDirectoryDestination(bundle, nameof(BundlePath), nameof(BundlePath));
        var bundleArtifacts = bundle == null
            ? System.Array.Empty<BundleArtifact>()
            : GetBundleArtifacts(bundle, output);
        if (bundle != null) ValidateBundleDestinations(output, bundle, bundleArtifacts);
        var story = BuildStory();
        if (NoLoop.IsPresent && MyInvocation.BoundParameters.ContainsKey(nameof(PlayCount)) && PlayCount != 1) {
            throw new PSArgumentException("NoLoop requires PlayCount 1. Supply one playback setting.");
        }
        var prepared = story.Prepare(new VisualStoryPlaybackOptions(
            TimeSpan.FromSeconds(EndHoldSeconds), TimeSpan.FromSeconds(TransitionSeconds), NoLoop.IsPresent ? 1 : PlayCount));
        var sampling = new VisualStoryFrameOptions(FramesPerSecond, AnimationScale, MaximumFrames);
        var directory = Path.GetDirectoryName(output);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory!);

        WriteArtifact(prepared, sampling, extension, output);

        if (bundle != null) {
            WriteBundle(story, prepared, sampling, bundle, output, bundleArtifacts);
        }
        if (Show.IsPresent) ImagePlayground.Helpers.Open(output, true);
        if (PassThru.IsPresent) WriteObject(story);
    }

    private VisualStory BuildStory() {
        if (ParameterSetName == StorySet) {
            if (_stories.Count != 1) throw new PSArgumentException("New-ImageStory accepts exactly one ChartForgeX VisualStory per output path.");
            return _stories[0];
        }
        var story = VisualStory.Create(Title).Size(Width, Height).Theme(Theme ?? VisualTheme.Graphite()).ThemeMode(ThemeMode.ToChartThemeMode());
        if (Style != null) story.Style(Style);
        if (Description.Length > 0) story.Description(Description);
        foreach (var sceneSpec in Scenes) {
            var scene = story.Scene(sceneSpec.Id, sceneSpec.Title, sceneSpec.DurationSeconds, sceneSpec.Layout);
            foreach (var panel in sceneSpec.Panels) scene.Panel(panel.Id, panel.Surface, panel.Title, panel.Weight);
        }
        foreach (var outcome in Outcomes) story.Outcome(outcome.Id, outcome.Label, outcome.PanelId);
        return story;
    }

    private void WriteBundle(
        VisualStory story,
        PreparedVisualStory prepared,
        VisualStoryFrameOptions sampling,
        string bundlePath,
        string resolvedOutputPath,
        IReadOnlyList<BundleArtifact> bundleArtifacts) {
        Directory.CreateDirectory(bundlePath);
        var baseName = Path.GetFileNameWithoutExtension(resolvedOutputPath);
        if (string.IsNullOrWhiteSpace(baseName)) baseName = "visual-story";
        var artifacts = new List<object>();
        foreach (var artifact in bundleArtifacts) {
            var format = artifact.Format;
            var path = artifact.Path;
            WriteArtifact(prepared, sampling, Path.GetExtension(path), path);
            artifacts.Add(new {
                role = format == "Png" ? "completed" : format == "Transcript" ? "transcript" : format == "Html" ? "html" : "animated",
                format = format == "Transcript" ? "text" : format.ToLowerInvariant(),
                path = Path.GetFileName(path)
            });
        }

        var outcome = string.Join(" ", story.Outcomes.Select(item => item.Label));
        var manifest = new {
            schemaVersion = 1,
            id = ToStoryId(baseName),
            title = story.Title,
            alt = story.Description.Length == 0 ? outcome : story.Description,
            caption = story.Description.Length == 0 ? null : story.Description,
            outcome,
            generatedAtUtc = CapturedAtUtc?.ToUniversalTime(),
            producer = BuildProducerName(),
            playback = new {
                contentSeconds = prepared.ContentDuration.TotalSeconds,
                durationSeconds = prepared.Duration.TotalSeconds,
                endHoldSeconds = prepared.Playback.EndHold.TotalSeconds,
                transitionSeconds = prepared.Playback.Transition.TotalSeconds,
                playCount = prepared.Playback.PlayCount,
                framesPerSecond = sampling.FramesPerSecond,
                outputScale = sampling.OutputScale,
                maximumFrames = sampling.MaximumFrames
            },
            chapters = prepared.Chapters.Select(chapter => new { id = chapter.Id, title = chapter.Title, startSeconds = chapter.Start.TotalSeconds, durationSeconds = chapter.Duration.TotalSeconds }),
            artifacts
        };
        OfficeImageFileWriter.WriteAllBytes(
            Path.Combine(bundlePath, "story.json"),
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(manifest, new JsonSerializerOptions {
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            })));
    }

    private BundleArtifact[] GetBundleArtifacts(string bundlePath, string resolvedOutputPath) {
        var baseName = Path.GetFileNameWithoutExtension(resolvedOutputPath);
        if (string.IsNullOrWhiteSpace(baseName)) baseName = "visual-story";
        var requested = new HashSet<string>(BundleFormats ?? System.Array.Empty<string>(), System.StringComparer.OrdinalIgnoreCase) {
            "Png"
        };
        var artifacts = new List<BundleArtifact>();
        foreach (var format in new[] { "Svg", "Html", "Png", "Gif", "Apng", "Transcript" }) {
            if (!requested.Contains(format)) continue;
            var extension = format switch {
                "Svg" => ".svg",
                "Html" => ".html",
                "Png" => ".png",
                "Gif" => ".gif",
                "Apng" => ".apng",
                _ => ".txt"
            };
            artifacts.Add(new BundleArtifact(format, Path.Combine(bundlePath, baseName + extension)));
        }
        return artifacts.ToArray();
    }

    private static void ValidateBundleDestinations(
        string outputPath,
        string bundlePath,
        IReadOnlyList<BundleArtifact> bundleArtifacts) {
        foreach (var artifact in bundleArtifacts) {
            if (!Directory.Exists(artifact.Path)) continue;
            throw new PSArgumentException(
                $"Bundle artifact destination must resolve to a file, but an existing directory was found: {artifact.Path}",
                nameof(BundlePath));
        }
        var manifestPath = Path.Combine(bundlePath, "story.json");
        if (Directory.Exists(manifestPath)) {
            throw new PSArgumentException(
                $"Bundle manifest destination must resolve to a file, but an existing directory was found: {manifestPath}",
                nameof(BundlePath));
        }

        var destinations = new List<string> { outputPath, manifestPath };
        destinations.AddRange(bundleArtifacts.Select(static artifact => artifact.Path));
        for (var leftIndex = 0; leftIndex < destinations.Count; leftIndex++) {
            for (var rightIndex = leftIndex + 1; rightIndex < destinations.Count; rightIndex++) {
                if (!AreSameDestination(destinations[leftIndex], destinations[rightIndex])) continue;
                throw new PSArgumentException(
                    $"Image story destinations must not reference the same canonical file identity: {destinations[leftIndex]} and {destinations[rightIndex]}",
                    nameof(BundlePath));
            }
        }
    }

    private static bool AreSameDestination(string left, string right) {
        return FileSystemPathIdentity.AreSamePath(left, right);
    }

    private readonly struct BundleArtifact {
        internal BundleArtifact(string format, string path) {
            Format = format;
            Path = path;
        }

        internal string Format { get; }
        internal string Path { get; }
    }

    private static string BuildProducerName() {
        var version = typeof(NewImageStoryCmdlet).Assembly.GetName().Version;
        return version == null ? "ImagePlayground" : $"ImagePlayground {version.Major}.{version.Minor}.{version.Build}";
    }

    private static string ToStoryId(string value) {
        var output = new StringBuilder(value.Length);
        var separator = false;
        foreach (var character in value.ToLowerInvariant()) {
            if (char.IsLetterOrDigit(character)) {
                output.Append(character);
                separator = false;
            } else if (!separator && output.Length > 0) {
                output.Append('-');
                separator = true;
            }
        }
        var id = output.ToString().Trim('-');
        return id.Length == 0 ? "visual-story" : id;
    }

    private void ValidateExtension(string extension, string output) {
        if (extension.Equals(".svg", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".html", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".htm", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".png", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".gif", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".apng", System.StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".txt", System.StringComparison.OrdinalIgnoreCase)) return;
        var exception = new PSArgumentException("Image story output supports only .svg, .html, .htm, .png, .gif, .apng, or .txt file extensions.");
        ThrowTerminatingError(new ErrorRecord(exception, "NewImageStoryUnsupportedExtension", ErrorCategory.InvalidArgument, output));
    }

    private static bool IsSameAsOrNestedBelowFilePath(string filePath, string bundlePath) {
        var normalizedFile = FileSystemPathIdentity.GetCanonicalPath(filePath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedBundle = FileSystemPathIdentity.GetCanonicalPath(bundlePath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var comparison = FileSystemPathIdentity.GetPathComparison(normalizedFile);
        if (string.Equals(normalizedFile, normalizedBundle, comparison)) {
            return true;
        }

        var filePrefix = normalizedFile + Path.DirectorySeparatorChar;
        return normalizedBundle.StartsWith(filePrefix, comparison);
    }

}
