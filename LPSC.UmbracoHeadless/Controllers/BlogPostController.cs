using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Core.Web;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Umbraco.Extensions;
using Newtonsoft.Json;
using Umbraco.Cms.Core.Services;
using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace LPSC.Controllers
{
    /// <summary>
    /// Route hijacking controller for blog post rendering
    /// This handles the actual routing for individual blog posts
    /// </summary>
    public class BlogPostController : RenderController
    {
        private readonly IMediaService _mediaService;
        private readonly ILogger<RenderController> _logger;
        private readonly IUmbracoContextAccessor _umbracoContextAccessor;

        public BlogPostController(
            ILogger<RenderController> logger,
            ICompositeViewEngine compositeViewEngine,
            IUmbracoContextAccessor umbracoContextAccessor,
            IMediaService mediaService)
            : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
            _mediaService = mediaService;
            _logger = logger;
            _umbracoContextAccessor = umbracoContextAccessor;
        }
        /// <summary>
        /// Handles the rendering of individual blog posts
        /// Route: /blogs/{slug}/ and /blogs-es/{slug}/
        /// </summary>
        public override IActionResult Index()
        {
            // Get the current page (blog post)
            var blogPost = CurrentPage;
            
            if (blogPost == null)
            {
                return NotFound();
            }

            // For headless/API usage, return JSON
            if (IsApiRequest())
            {
                // Get the requested culture from the URL or default
                var culture = blogPost.GetCultureFromDomains() ?? "en-US";

                var response = new
                {
                    id = blogPost.Id,
                    titleEn = blogPost.Value<string>("title", "en-US") ?? "",
                    titleEs = blogPost.Value<string>("title", "es-MX") ?? "",
                    contentEn = ProcessContentMediaUrls(blogPost.Value<string>("content", "en-US") ?? ""),
                    contentEs = ProcessContentMediaUrls(blogPost.Value<string>("content", "es-MX") ?? ""),
                    publishDate = blogPost.Value<DateTime>("publishDate"),
                    featuredImage = ResolveMediaDetails(blogPost.Value<string>("featuredImage")),
                    // Use English slug as primary for SEO
                    slug = blogPost.Value<string>("blogSlug", "en-US") ?? "",
                    slugEn = blogPost.Value<string>("blogSlug", "en-US"),
                    slugEs = blogPost.Value<string>("blogSlug", "es-MX"),
                    culture = culture,
                    url = blogPost.Url(),
                    absoluteUrl = blogPost.Url(mode: UrlMode.Absolute),
                    // Simplified URL structure using English slug
                    urls = new
                    {
                        english = $"/blog/{blogPost.Value<string>("blogSlug", "en-US")}/",
                        spanish = $"/es/blog/{blogPost.Value<string>("blogSlug", "en-US")}/"
                    }
                };

                return Json(response);
            }

            // For traditional rendering, return view (if you have templates)
            return View();
        }

        /// <summary>
        /// Determines if the request is for API/JSON response
        /// </summary>
        private bool IsApiRequest()
        {
            var acceptHeader = Request.Headers["Accept"].ToString();
            var apiKeyHeader = Request.Headers["Api-Key"].ToString();

            return acceptHeader.Contains("application/json") ||
                   !string.IsNullOrEmpty(apiKeyHeader) ||
                   Request.Query.ContainsKey("format") && Request.Query["format"] == "json";
        }

        /// <summary>
        /// Processes content to resolve media URLs in img tags
        /// </summary>
        private string ProcessContentMediaUrls(string? content)
        {
            if (string.IsNullOrEmpty(content))
                return content ?? "";

            try
            {
                // Parse the JSON content if it's in JSON format
                if (content.StartsWith("{") && content.Contains("\"markup\""))
                {
                    var contentJson = JObject.Parse(content);
                    var markup = contentJson["markup"]?.ToString();

                    if (!string.IsNullOrEmpty(markup))
                    {
                        // Process the markup to replace media URLs
                        markup = ResolveMediaUrlsInHtml(markup);
                        contentJson["markup"] = markup;
                        return contentJson.ToString();
                    }
                }
                // If it's plain HTML, process it directly
                else if (content.Contains("umb://media/"))
                {
                    return ResolveMediaUrlsInHtml(content);
                }

                return content;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing content media URLs");
                return content;
            }
        }

        /// <summary>
        /// Resolves media URLs in HTML content
        /// </summary>
        private string ResolveMediaUrlsInHtml(string html)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            // Pattern to match media IDs in data-udi attribute
            var pattern = @"data-udi\s*=\s*\\*""umb://media/([a-f0-9-]+)\\*""";
            var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase);

            foreach (Match match in matches)
            {
                var mediaId = match.Groups[1].Value;

                // Try to resolve the media URL
                var mediaUrl = GetMediaUrlById(mediaId);

                if (!string.IsNullOrEmpty(mediaUrl))
                {
                    // Find the complete img tag containing this data-udi
                    var imgPattern = $@"<img\s+[^>]*data-udi\s*=\s*\\*""umb://media/{Regex.Escape(mediaId)}\\*""[^>]*>";
                    var imgMatch = Regex.Match(html, imgPattern, RegexOptions.IgnoreCase);

                    if (imgMatch.Success)
                    {
                        var originalImg = imgMatch.Value;
                        var updatedImg = originalImg;

                        // Replace the src attribute
                        var srcPattern = @"src\s*=\s*\\*""[^""\\]*\\*""";
                        if (Regex.IsMatch(updatedImg, srcPattern))
                        {
                            // Replace existing src
                            updatedImg = Regex.Replace(updatedImg, srcPattern, $"src=\"{mediaUrl}\"");
                        }
                        else
                        {
                            // Add src attribute after <img
                            updatedImg = Regex.Replace(updatedImg, @"<img\s+", $"<img src=\"{mediaUrl}\" ");
                        }

                        // Replace in the original HTML
                        html = html.Replace(originalImg, updatedImg);
                    }
                }
            }

            return html;
        }

        /// <summary>
        /// Gets media URL by ID
        /// </summary>
        private string? GetMediaUrlById(string mediaIdString)
        {
            try
            {
                // Remove hyphens if present (support both formats)
                var cleanMediaId = mediaIdString.Replace("-", "");

                // Try parsing with hyphens first (standard GUID format)
                if (!Guid.TryParse(mediaIdString, out var mediaId))
                {
                    // If that fails, try adding hyphens in the standard positions
                    if (cleanMediaId.Length == 32)
                    {
                        var guidString = $"{cleanMediaId.Substring(0, 8)}-{cleanMediaId.Substring(8, 4)}-{cleanMediaId.Substring(12, 4)}-{cleanMediaId.Substring(16, 4)}-{cleanMediaId.Substring(20, 12)}";
                        if (!Guid.TryParse(guidString, out mediaId))
                        {
                            _logger.LogWarning($"Could not parse media ID: {mediaIdString}");
                            return null;
                        }
                    }
                    else
                    {
                        return null;
                    }
                }

                var umbracoContext = _umbracoContextAccessor.GetRequiredUmbracoContext();
                var publishedMedia = umbracoContext.Media?.GetById(mediaId);

                if (publishedMedia != null)
                {
                    return publishedMedia.Url();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting media URL for ID: {mediaIdString}");
            }

            return null;
        }

        /// <summary>
        /// Resolves media details from a featured image JSON string
        /// </summary>
        private string ResolveMediaDetails(string? featuredImageJson)
        {
            if (string.IsNullOrEmpty(featuredImageJson))
                return "[]";

            try
            {
                // Parse the JSON to get media references
                var mediaReferences = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(featuredImageJson);
                if (mediaReferences == null || !mediaReferences.Any())
                    return "[]";

                var resolvedMedia = new List<object>();

                foreach (var reference in mediaReferences)
                {
                    if (reference.ContainsKey("mediaKey"))
                    {
                        var mediaKeyString = reference["mediaKey"]?.ToString();
                        if (!string.IsNullOrEmpty(mediaKeyString) && Guid.TryParse(mediaKeyString, out var mediaKey))
                        {
                            // Get the media item from the media service
                            var mediaItem = _mediaService.GetById(mediaKey);
                            if (mediaItem != null)
                            {
                                // Get the published media content from current context
                                var umbracoContext = _umbracoContextAccessor.GetRequiredUmbracoContext();
                                var publishedMedia = umbracoContext.Media?.GetById(mediaKey);

                                if (publishedMedia != null)
                                {
                                    var mediaObject = new
                                    {
                                        focalPoint = (object?)null,
                                        crops = new object[] { },
                                        id = mediaKey.ToString(),
                                        name = publishedMedia.Name,
                                        mediaType = publishedMedia.ContentType.Alias,
                                        url = publishedMedia.Url(),
                                        extension = System.IO.Path.GetExtension(publishedMedia.Url())?.TrimStart('.'),
                                        width = publishedMedia.Value<int?>("umbracoWidth") ?? 0,
                                        height = publishedMedia.Value<int?>("umbracoHeight") ?? 0,
                                        bytes = publishedMedia.Value<int?>("umbracoBytes") ?? 0,
                                        properties = new { }
                                    };
                                    resolvedMedia.Add(mediaObject);
                                }
                            }
                        }
                    }
                }

                return JsonConvert.SerializeObject(resolvedMedia);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving media details");
                return featuredImageJson ?? "[]"; // Return original if resolution fails
            }
        }
    }

    /// <summary>
    /// Route hijacking controller for blog root/listing page
    /// This handles the blog listing pages
    /// </summary>
    public class BlogRootController : RenderController
    {
        public BlogRootController(
            ILogger<RenderController> logger,
            ICompositeViewEngine compositeViewEngine,
            IUmbracoContextAccessor umbracoContextAccessor)
            : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
        }
        /// <summary>
        /// Handles the rendering of blog listing pages
        /// Route: /blogs/ and /blogs-es/
        /// </summary>
        public override IActionResult Index()
        {
            var blogRoot = CurrentPage;
            
            if (blogRoot == null)
            {
                return NotFound();
            }

            // Get all blog posts under this root
            var culture = blogRoot.GetCultureFromDomains() ?? "en-US";
            var children = blogRoot.Children ?? Enumerable.Empty<IPublishedContent>();
            var blogPosts = children
                .Where(x => x.ContentType.Alias == "blogPost")
                .Where(x => x.IsVisible())
                .OrderByDescending(x => x.Value<DateTime>("publishDate"))
                .Select(post => new
                {
                    id = post.Id,
                    titleEn = post.Value<string>("title", "en-US") ?? "",
                    titleEs = post.Value<string>("title", "es-MX") ?? "",
                    publishDate = post.Value<DateTime>("publishDate"),
                    slugEn = post.Value<string>("blogSlug", "en-US") ?? "",
                    slugEs = post.Value<string>("blogSlug", "es-MX") ?? "",
                    url = post.Url(),
                    absoluteUrl = post.Url(mode: UrlMode.Absolute),
                    excerptEn = TruncateContent(post.Value<string>("content", "en-US") ?? "", 150),
                    excerptEs = TruncateContent(post.Value<string>("content", "es-MX") ?? "", 150)
                })
                .ToList();

            // For API requests, return JSON
            if (IsApiRequest())
            {
                var response = new
                {
                    blogRoot = new
                    {
                        id = blogRoot.Id,
                        name = blogRoot.Name,
                        pageTitle = blogRoot.Value<string>("pageTitle"),
                        description = blogRoot.Value<string>("description"),
                        culture = blogRoot.GetCultureFromDomains() ?? "en-US"
                    },
                    posts = blogPosts,
                    totalPosts = blogPosts.Count,
                    culture = blogRoot.GetCultureFromDomains() ?? "en-US"
                };

                return Json(response);
            }

            // For traditional rendering
            return View();
        }

        /// <summary>
        /// Determines if the request is for API/JSON response
        /// </summary>
        private bool IsApiRequest()
        {
            var acceptHeader = Request.Headers["Accept"].ToString();
            var apiKeyHeader = Request.Headers["Api-Key"].ToString();
            
            return acceptHeader.Contains("application/json") || 
                   !string.IsNullOrEmpty(apiKeyHeader) ||
                   Request.Query.ContainsKey("format") && Request.Query["format"] == "json";
        }

        /// <summary>
        /// Truncates content for excerpt display
        /// </summary>
        private string TruncateContent(string content, int maxLength)
        {
            if (string.IsNullOrEmpty(content))
                return string.Empty;

            // Remove HTML tags for excerpt
            var plainText = System.Text.RegularExpressions.Regex.Replace(content, "<.*?>", string.Empty);
            
            if (plainText.Length <= maxLength)
                return plainText;

            return plainText.Substring(0, maxLength) + "...";
        }
    }
}