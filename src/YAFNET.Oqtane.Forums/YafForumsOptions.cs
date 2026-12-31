namespace YAF.OqtaneForums;

/// <summary>
/// Options for running YAF.NET inside Oqtane, bound from the <c>YafForums</c> configuration section.
/// </summary>
public class YafForumsOptions
{
    /// <summary>
    /// The configuration section name.
    /// </summary>
    public const string SectionName = "YafForums";

    /// <summary>
    /// The name of the connection string of the forum. Both applications use <c>DefaultConnection</c>, this one
    /// replaces it for the forum. If it is not set, the forum uses the database of Oqtane.
    /// </summary>
    public const string ConnectionStringName = "YafForums";

    /// <summary>
    /// The area (and url segment) of the forum pages, fixed by the <c>YAFNET.RazorPages</c> package.
    /// </summary>
    public const string Area = "Forums";

    /// <summary>
    /// Gets or sets the url of the Oqtane login page.
    /// </summary>
    public string LoginUrl { get; set; } = "/login";

    /// <summary>
    /// Gets or sets the url of the Oqtane registration page.
    /// </summary>
    public string RegisterUrl { get; set; } = "/register";

    /// <summary>
    /// Gets or sets a value indicating whether a forum user is created automatically the first time a signed in
    /// Oqtane user visits the forum.
    /// </summary>
    public bool AutoProvisionUsers { get; set; } = true;
}
