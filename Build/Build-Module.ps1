param(
    [ValidateSet('Manifest', 'Documentation', 'Build', 'Publish')]
    [string] $RunMode = 'Build',

    [bool] $SignModule = $true,

    [bool] $SkipInstall = $false,

    [string] $PowerShellGalleryApiKeyPath = 'C:\Support\Important\PowerShellGalleryAPI.txt',

    [string] $GitHubApiKeyPath = 'C:\Support\Important\GitHubAPI.txt'
)

Import-Module PSPublishModule -MinimumVersion 3.0.93 -Force -ErrorAction Stop

Build-Module -ModuleName 'ImagePlayground' -RunMode $RunMode -SkipInstall:$SkipInstall {
    # Usual defaults as per standard module
    $Manifest = [ordered] @{
        # Minimum version of the Windows PowerShell engine required by this module
        PowerShellVersion      = '5.1'
        # prevent using over CORE/PS 7
        CompatiblePSEditions   = @('Desktop', 'Core')
        # ID used to uniquely identify this module
        GUID                   = 'ff5469f2-c542-4318-909e-fd054d16821f'
        # Version number of this module.
        ModuleVersion          = '3.2.X'
        AliasesToExport        = @('New-QRCode', 'New-QRCodeWiFi')
        # Author of this module
        Author                 = 'Przemyslaw Klys'
        # Company or vendor of this module
        CompanyName            = 'Evotec'
        # Copyright statement for this module
        Copyright              = "(c) 2011 - $((Get-Date).Year) Przemyslaw Klys @ Evotec. All rights reserved."
        # Description of the functionality provided by this module
        Description            = 'Unified PowerShell commands for image processing, charts, topology diagrams, visual stories, QR codes, and barcodes.'
        # Tags applied to this module. These help with module discovery in online galleries.
        Tags                   = @('windows', 'image', 'image-processing', 'charts', 'topology', 'visual-stories', 'demos', 'qrcodes', 'barcodes')
        # A URL to the main website for this project.
        ProjectUri             = 'https://github.com/EvotecIT/ImagePlayground'

        IconUri                = 'https://evotec.xyz/wp-content/uploads/2022/07/ImagePlayground.png'

        LicenseUri             = 'https://github.com/EvotecIT/ImagePlayground/blob/master/LICENSE'

        DotNetFrameworkVersion = '4.7.2'
    }
    New-ConfigurationManifest @Manifest
    # Add external module dependencies, using loop for simplicity
    #New-ConfigurationModule -Type ExternalModule -Name 'Microsoft.PowerShell.Management', 'Microsoft.PowerShell.Utility'

    # Add approved modules, that can be used as a dependency, but only when specific function from those modules is used
    # And on that time only that function and dependant functions will be copied over
    # Keep in mind it has it's limits when "copying" functions such as it should not depend on DLLs or other external files
    #New-ConfigurationModule -Type ApprovedModule -Name 'PSSharedGoods', 'PSWriteColor', 'Connectimo', 'PSUnifi', 'PSWebToolbox', 'PSMyPassword'

    $ConfigurationFormat = [ordered] @{
        RemoveComments                              = $false

        PlaceOpenBraceEnable                        = $true
        PlaceOpenBraceOnSameLine                    = $true
        PlaceOpenBraceNewLineAfter                  = $true
        PlaceOpenBraceIgnoreOneLineBlock            = $true

        PlaceCloseBraceEnable                       = $true
        PlaceCloseBraceNewLineAfter                 = $false
        PlaceCloseBraceIgnoreOneLineBlock           = $false
        PlaceCloseBraceNoEmptyLineBefore            = $true

        UseConsistentIndentationEnable              = $true
        UseConsistentIndentationKind                = 'space'
        UseConsistentIndentationPipelineIndentation = 'IncreaseIndentationAfterEveryPipeline'
        UseConsistentIndentationIndentationSize     = 4

        UseConsistentWhitespaceEnable               = $true
        UseConsistentWhitespaceCheckInnerBrace      = $true
        UseConsistentWhitespaceCheckOpenBrace       = $true
        UseConsistentWhitespaceCheckOpenParen       = $true
        UseConsistentWhitespaceCheckOperator        = $true
        UseConsistentWhitespaceCheckPipe            = $true
        UseConsistentWhitespaceCheckSeparator       = $true

        AlignAssignmentStatementEnable              = $true
        AlignAssignmentStatementCheckHashtable      = $true

        UseCorrectCasingEnable                      = $true
    }
    # format PSD1 and PSM1 files when merging into a single file
    # enable formatting is not required as Configuration is provided
    New-ConfigurationFormat -ApplyTo 'OnMergePSM1', 'OnMergePSD1' -Sort None @ConfigurationFormat
    # format PSD1 and PSM1 files within the module
    # enable formatting is required to make sure that formatting is applied (with default settings)
    New-ConfigurationFormat -ApplyTo 'DefaultPSD1', 'DefaultPSM1' -Sort None @ConfigurationFormat
    # when creating PSD1 use special style without comments and with only required parameters
    New-ConfigurationFormat -ApplyTo 'DefaultPSD1', 'OnMergePSD1' -PSD1Style 'Minimal'

    # configuration for documentation, at the same time it enables documentation processing
    New-ConfigurationDocumentation -Enable:$true -SkipFallbackExamples -SyncExternalHelpToProjectRoot -PathReadme 'Docs\Readme.md' -Path 'Docs'

    New-ConfigurationImportModule -ImportSelf #-ImportRequiredModules

    $newConfigurationBuildSplat = @{
        Enable                            = $true
        SignModule                        = $SignModule
        MergeModuleOnBuild                = $true
        MergeFunctionsFromApprovedModules = $true
        CertificateThumbprint             = '92e95fb58effa6a4a75e77a33cdd6bfe6dd30f1a'
        #DotSourceLibraries                = $false
        #DotSourceClasses                  = $false
        #SeparateFileLibraries             = $true
        #DeleteTargetModuleBeforeBuild     = $true

        ResolveBinaryConflicts            = $true
        ResolveBinaryConflictsName        = 'ImagePlayground.PowerShell'
        NETProjectName                    = 'ImagePlayground.PowerShell'
        NETProjectPath                    = 'Sources\ImagePlayground.PowerShell\ImagePlayground.PowerShell.csproj'
        NETConfiguration                  = 'Release'
        NETFramework                      = 'net10.0', 'net472'
        NETAssemblyLoadContext            = $true
        NETAssemblyTypeAcceleratorMode    = 'Enums'
        NETAssemblyTypeAcceleratorAssemblies = @(
            'ChartForgeX'
            'ChartForgeX.Visuals'
            'ChartForgeX.Stories'
            'CodeGlyphX'
            'ImagePlayground'
            'ImagePlayground.PowerShell'
        )
        # Register shared enums from the assemblies above and explicitly select the additional
        # types that are part of the image scripting surface.
        NETAssemblyTypeAccelerators       = @(
            'ChartForgeX.Composition.VisualCanvas'
            'ChartForgeX.Composition.VisualCanvasInfoTileLayer'
            'ChartForgeX.Composition.VisualCanvasLayer'
            'ChartForgeX.Composition.VisualCanvasTextLayer'
            'ChartForgeX.Core.Chart'
            'ChartForgeX.Core.ChartCalendarHeatmapItem'
            'ChartForgeX.Core.ChartSeries'
            'ChartForgeX.Core.ChartSeriesId'
            'ChartForgeX.Core.ChartObservationId'
            'ChartForgeX.Icon'
            'ChartForgeX.Motion.VisualMotionCue'
            'ChartForgeX.Motion.VisualMotionPresentation'
            'ChartForgeX.Motion.VisualMotionTimeline'
            'ChartForgeX.Primitives.ChartColor'
            'ChartForgeX.Primitives.ChartPoint'
            'ChartForgeX.Raster.RasterImageDecoder'
            'ChartForgeX.Rendering.VisualLayoutOptions'
            'ChartForgeX.Rendering.VisualRenderContext'
            'ChartForgeX.Rendering.VisualSize'
            'ChartForgeX.Stories.StorySourceText'
            'ChartForgeX.Stories.StorySourceTimeline'
            'ChartForgeX.Stories.StoryReplay'
            'ChartForgeX.Stories.VisualStorySourceOptions'
            'ChartForgeX.Stories.VisualStoryTerminalOptions'
            'ChartForgeX.Stories.VisualStory'
            'ChartForgeX.Stories.VisualStoryStyleOptions'
            'ChartForgeX.Stories.VisualStoryThemes'
            'ChartForgeX.Terminal.TerminalStory'
            'ChartForgeX.Terminal.TerminalTable'
            'ChartForgeX.Terminal.TerminalThemes'
            'ChartForgeX.Terminal.TerminalStyleOptions'
            'ChartForgeX.Themes.VisualTheme'
            'ChartForgeX.Themes.VisualThemeBuilder'
            'ChartForgeX.Themes.VisualTypography'
            'ChartForgeX.Themes.VisualDesignTokens'
            'ChartForgeX.Tone'
            'ChartForgeX.Topology.TopologyChart'
            'ChartForgeX.Topology.TopologyEdge'
            'ChartForgeX.Topology.TopologyGroup'
            'ChartForgeX.Topology.TopologyNode'
            'ChartForgeX.Topology.TopologyMotionOptions'
            'ChartForgeX.Topology.TopologyMotionExtensions'
            'ChartForgeX.Topology.TopologyRenderOptions'
            'ChartForgeX.Topology.TopologyScenario'
            'ChartForgeX.Topology.TopologyScenarioStep'
            'ChartForgeX.Topology.TopologyLayoutDiagnosticReport'
            'ChartForgeX.Topology.TopologyNodeDetail'
            'ChartForgeX.Topology.TopologyNodePort'
            'ChartForgeX.Topology.TopologyTeamMember'
            'ChartForgeX.VisualArtifacts.VisualArtifact'
            'ChartForgeX.VisualArtifacts.VisualArtifactRenderOptions'
            'ChartForgeX.VisualArtifacts.VisualWatermark'
            'ChartForgeX.VisualBlocks.ActivityTimelineBlock'
            'ChartForgeX.VisualBlocks.ActivityTimelineItem'
            'ChartForgeX.VisualBlocks.ChartList'
            'ChartForgeX.VisualBlocks.MetricCard'
            'ChartForgeX.VisualBlocks.ChartTable'
            'ChartForgeX.VisualBlocks.VisualGrid'
            'ChartForgeX.VisualBlocks.VisualGridItem'
            'CodeGlyphX.QrPixelDecodeOptions'
            'CodeGlyphX.ScanOptions'
            'CodeGlyphX.ImageDecodeOptions'
            'CodeGlyphX.BarcodeDecodeOptions'
            'CodeGlyphX.ScanResult'
            'CodeGlyphX.DetectedSymbol'
            'ImagePlayground.Image'
            'ImagePlayground.PowerShell.ImageConsoleStoryStep'
            'ImagePlayground.Rectangle'
            'OfficeIMO.OfficeColor'
            'OfficeIMO.Drawing.OfficeExifTag'
            'OfficeIMO.Drawing.OfficeExifValue'
            'OfficeIMO.Drawing.OfficeExifDataType'
            'OfficeIMO.Drawing.OfficeExifDirectory'
            'OfficeIMO.Drawing.OfficeHeifImageInfo'
            'OfficeIMO.Drawing.OfficeHeifItemInfo'
            'OfficeIMO.Drawing.OfficeHeifItemPropertyAssociationInfo'
            'OfficeIMO.Drawing.OfficeHeifItemLocationInfo'
            'OfficeIMO.Drawing.OfficeHeifItemExtentInfo'
            'OfficeIMO.Drawing.OfficeHeifItemReference'
            'OfficeIMO.Drawing.OfficeHeifMetadataReader'
            'OfficeIMO.Drawing.OfficeImageMetadata'
            'OfficeIMO.Drawing.OfficeImageMetadataProfileKinds'
            'OfficeIMO.Drawing.OfficeImageResolutionUnit'
            'OfficeIMO.Drawing.OfficeImageResolution'
            'OfficeIMO.Drawing.OfficePoint'
            'OfficeIMO.Drawing.OfficeImageFit'
            'OfficeIMO.Drawing.OfficeRasterDecodeOptions'
            'OfficeIMO.Drawing.OfficeRasterEncodingOptions'
            'OfficeIMO.Drawing.OfficeRasterEncodingResult'
            'OfficeIMO.Drawing.OfficeRasterResizeOptions'
            'OfficeIMO.Drawing.OfficeRasterResizePlan'
            'OfficeIMO.Drawing.OfficeRasterTextOptions'
            'OfficeIMO.Drawing.OfficeRasterResamplingMode'
            'OfficeIMO.Drawing.OfficeRasterResamplingColorSpace'
            'OfficeIMO.Drawing.OfficeRasterColorMatrix'
            'OfficeIMO.Drawing.OfficeRasterComparisonResult'
            'OfficeIMO.Drawing.OfficeRasterFrame'
            'OfficeIMO.Drawing.OfficeRasterFrames'
            'OfficeIMO.Drawing.OfficeRasterGrayscaleMode'
            'OfficeIMO.Drawing.OfficeRasterImage'
            'OfficeIMO.Drawing.OfficeRational'
            'OfficeIMO.Drawing.OfficeSignedRational'
            'OfficeIMO.Drawing.OfficeTextAlignment'
            'OfficeIMO.Drawing.OfficeTextVerticalAlignment'
        )
        NETBinaryModuleDocumentation      = $true
        #NETExcludeMainLibrary             = $true
        NETExcludeLibraryFilter           = @(
            #'System.Management.*.dll'
        )
        DotSourceLibraries                = $true
        DotSourceClasses                  = $true
        #SeparateFileLibraries             = $true
        DeleteTargetModuleBeforeBuild     = $true
        MergeLibraryDebugging             = $false
        NETHandleRuntimes                 = $true
    }

    New-ConfigurationBuild @newConfigurationBuildSplat #-DotSourceLibraries -DotSourceClasses -MergeModuleOnBuild -Enable -SignModule -DeleteTargetModuleBeforeBuild -CertificateThumbprint '483292C9E317AA13B07BB7A96AE9D1A5ED9E7703' -MergeFunctionsFromApprovedModules

    New-ConfigurationProjectBuild -Name 'ImagePlayground' -ConfigPath 'Build\project.build.json' -Enabled:$false -BuildBeforeModule -UseAsReleaseVersionSource -ProvideLocalNuGetFeed -PublishNuget
    New-ConfigurationRelease -StageRoot 'Artefacts\UploadReady' -VersionSource ProjectBuild -PrimaryProject 'ImagePlayground' -SynchronizeModuleVersion -BuildOrder 'Packages', 'Module' -PublishOrder 'NuGet', 'PowerShellGallery', 'GitHub'

    $newConfigurationArtefactSplat = @{
        Type                = 'Unpacked'
        Enable              = $true
        Path                = 'Artefacts\Unpacked'
        ModulesPath         = 'Modules'
        RequiredModulesPath = 'Modules'
        AddRequiredModules  = $true
        CopyFiles           = @{
            #"Examples\PublishingExample\Example-ExchangeEssentials.ps1" = "RunMe.ps1"
        }
    }
    New-ConfigurationArtefact @newConfigurationArtefactSplat -CopyFilesRelative
    $newConfigurationArtefactSplat = @{
        Type                = 'Packed'
        Enable              = $true
        Path                = 'Artefacts\Packed'
        ModulesPath         = 'Modules'
        RequiredModulesPath = 'Modules'
        AddRequiredModules  = $true
        CopyFiles           = @{
            #"Examples\PublishingExample\Example-ExchangeEssentials.ps1" = "RunMe.ps1"
        }
        ArtefactName        = '<ModuleName>.v<ModuleVersion>.zip'
    }
    New-ConfigurationArtefact @newConfigurationArtefactSplat

    #New-ConfigurationTest -TestsPath "$PSScriptRoot\..\Tests" -Enable

    # global options for publishing to github/psgallery
    New-ConfigurationPublish -Type PowerShellGallery -FilePath $PowerShellGalleryApiKeyPath -Enabled:$false -UseAsDependencyVersionSource
    New-ConfigurationPublish -Type GitHub -FilePath $GitHubApiKeyPath -UserName 'EvotecIT' -Enabled:$false -RepositoryName 'ImagePlayground' -OverwriteTagName 'ImagePlayground-PowerShellModule.<TagModuleVersionWithPreRelease>'

} -ExitCode
