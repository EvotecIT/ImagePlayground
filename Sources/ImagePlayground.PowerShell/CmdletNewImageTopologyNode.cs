using ChartForgeX.Topology;
using System.Management.Automation;

namespace ImagePlayground.PowerShell;

/// <summary>Creates a topology node definition.</summary>
/// <para>Use this cmdlet inside <c>New-ImageTopology</c> to describe a node in a topology diagram.</para>
/// <example>
///   <summary>Create an API node</summary>
///   <prefix>PS&gt; </prefix>
///   <code>New-ImageTopologyNode -Id api -Label 'API' -Kind Service -Status Healthy -Symbol API</code>
///   <para>Creates a ChartForgeX topology node that can be rendered by New-ImageTopology.</para>
/// </example>
/// <example>
///   <summary>Place tiers in columns with the Layered layout</summary>
///   <prefix>PS&gt; </prefix>
///   <code>New-ImageTopology -Layout Layered -Direction LeftToRight -FilePath tiers.png -TopologyDefinition {
///     New-ImageTopologyNode gateway Gateway -Kind Gateway -Layer 0
///     New-ImageTopologyNode orders Orders -Kind Service -Layer 1
///     New-ImageTopologyNode sql 'Orders DB' -Kind Database -Layer 2
///     New-ImageTopologyEdge gateway orders -Direction Forward
///     New-ImageTopologyEdge orders sql -Direction Forward
/// }</code>
///   <para>-Layer pins each node to a column, so the diagram reads gateway, services, data from left to right.</para>
/// </example>
[Cmdlet(VerbsCommon.New, "ImageTopologyNode")]
[OutputType(typeof(TopologyNode))]
public sealed class NewImageTopologyNodeCmdlet : PSCmdlet {
    private TopologyNodePort[] _ports = System.Array.Empty<TopologyNodePort>();
    private TopologyNodeDetail[] _details = System.Array.Empty<TopologyNodeDetail>();

    /// <para>Stable node identifier used by topology edges.</para>
    [Parameter(Mandatory = true, Position = 0)]
    public string Id { get; set; } = string.Empty;

    /// <para>Node label rendered in the diagram.</para>
    [Parameter(Mandatory = true, Position = 1)]
    public string Label { get; set; } = string.Empty;

    /// <para>Optional node subtitle.</para>
    [Parameter]
    public string Subtitle { get; set; } = string.Empty;

    /// <para>Node kind used for icon and legend selection.</para>
    [Parameter]
    public TopologyNodeKind Kind { get; set; } = TopologyNodeKind.Generic;

    /// <para>Node health or state.</para>
    [Parameter]
    public TopologyHealthStatus Status { get; set; } = TopologyHealthStatus.Unknown;

    /// <para>Optional parent group identifier.</para>
    [Parameter]
    public string GroupId { get; set; } = string.Empty;

    /// <para>Assigns the node's X coordinate. Supplying it marks the node as manually positioned, including when a topology layout is selected.</para>
    [Parameter]
    public double X { get; set; }

    /// <para>Layer (column or row) for the Layered layout, starting at 0. Nodes in the same layer line up; edges usually flow from lower to higher layers.</para>
    /// <para>Without it, Layered groups nodes by their Kind.</para>
    [Parameter]
    [ValidateRange(0, 1000)]
    public int Layer { get; set; }

    /// <para>Manual Y coordinate. Automatic layouts can ignore this value.</para>
    [Parameter]
    public double Y { get; set; }

    /// <para>Optional node longitude for geographic layouts.</para>
    [Parameter]
    public double Longitude { get; set; }

    /// <para>Optional node latitude for geographic layouts.</para>
    [Parameter]
    public double Latitude { get; set; }

    /// <para>Node width in pixels.</para>
    [Parameter]
    public double Width { get; set; } = 120;

    /// <para>Node height in pixels.</para>
    [Parameter]
    public double Height { get; set; } = 64;

    /// <para>Short symbol rendered inside or near the node icon.</para>
    [Parameter]
    public string Symbol { get; set; } = string.Empty;

    /// <para>Reusable ChartForgeX icon identifier.</para>
    [Parameter]
    public string IconId { get; set; } = string.Empty;

    /// <para>Optional node display mode override.</para>
    [Parameter]
    public TopologyNodeDisplayMode DisplayMode { get; set; } = TopologyNodeDisplayMode.Card;

    /// <para>Optional short badge text.</para>
    [Parameter]
    public string Badge { get; set; } = string.Empty;

    /// <para>Optional node accent color as a CSS hex color.</para>
    [Parameter]
    public string Color { get; set; } = string.Empty;

    /// <para>Optional node fill color as a CSS hex color.</para>
    [Parameter]
    public string BackgroundColor { get; set; } = string.Empty;

    /// <para>Optional drill-down link for SVG and HTML outputs.</para>
    [Parameter]
    public string Href { get; set; } = string.Empty;

    /// <para>Optional tooltip for SVG and HTML outputs.</para>
    [Parameter]
    public string Tooltip { get; set; } = string.Empty;

    /// <para>Named attachment ports created by New-ImageTopologyNodePort.</para>
    [Parameter]
    public TopologyNodePort[] Port {
        get => _ports;
        set => _ports = value ?? System.Array.Empty<TopologyNodePort>();
    }

    /// <para>Typed card detail rows created by New-ImageTopologyNodeDetail.</para>
    [Parameter]
    public TopologyNodeDetail[] Detail {
        get => _details;
        set => _details = value ?? System.Array.Empty<TopologyNodeDetail>();
    }

    /// <summary>Emits a topology node definition.</summary>
    protected override void ProcessRecord() {
        var node = new TopologyNode {
            Id = Id,
            Label = Label,
            Kind = Kind,
            Status = Status,
            Width = Width,
            Height = Height
        };
        // Assigning X or Y marks the node as manually positioned in ChartForgeX, so only bound values are applied.
        if (MyInvocation.BoundParameters.ContainsKey(nameof(X))) {
            node.X = X;
        }
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Y))) {
            node.Y = Y;
        }
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Layer))) {
            node.Metadata["layer"] = Layer.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrWhiteSpace(Subtitle)) {
            node.Subtitle = Subtitle;
        }
        if (!string.IsNullOrWhiteSpace(GroupId)) {
            node.GroupId = GroupId;
        }
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Longitude))) {
            node.Longitude = Longitude;
        }
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Latitude))) {
            node.Latitude = Latitude;
        }
        if (!string.IsNullOrWhiteSpace(Symbol)) {
            node.Symbol = Symbol;
        }
        if (!string.IsNullOrWhiteSpace(IconId)) {
            node.IconId = IconId;
        }
        if (MyInvocation.BoundParameters.ContainsKey(nameof(DisplayMode))) {
            node.DisplayMode = DisplayMode;
        }
        if (!string.IsNullOrWhiteSpace(Badge)) {
            node.Badge = Badge;
        }
        if (!string.IsNullOrWhiteSpace(Color)) {
            node.Color = ChartForgeX.Primitives.ChartColor.Parse(Color);
        }
        if (!string.IsNullOrWhiteSpace(BackgroundColor)) {
            node.BackgroundColor = ChartForgeX.Primitives.ChartColor.Parse(BackgroundColor);
        }
        if (!string.IsNullOrWhiteSpace(Href)) {
            node.Href = Href;
        }
        if (!string.IsNullOrWhiteSpace(Tooltip)) {
            node.Tooltip = Tooltip;
        }

        foreach (TopologyNodePort port in Port) {
            if (port == null) {
                throw new PSArgumentException("Port cannot contain null entries.", nameof(Port));
            }
            node.Ports.Add(port);
        }
        foreach (TopologyNodeDetail detail in Detail) {
            if (detail == null) {
                throw new PSArgumentException("Detail cannot contain null entries.", nameof(Detail));
            }
            node.Details.Add(detail);
        }

        WriteObject(node);
    }
}
