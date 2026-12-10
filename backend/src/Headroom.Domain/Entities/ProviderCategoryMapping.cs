namespace Headroom.Domain.Entities;

/// <summary>Maps a provider category code to a category template (BLU-002 §3.18 <c>provider_category_map</c>).</summary>
public sealed class ProviderCategoryMapping
{
    /// <summary>Provider code, e.g. <c>plaid</c>.</summary>
    public required string Provider { get; set; }

    /// <summary>Provider category code, primary or detailed.</summary>
    public required string ProviderCategory { get; set; }

    /// <summary>Target template code.</summary>
    public required string TemplateCode { get; set; }
}
