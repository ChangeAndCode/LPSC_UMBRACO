using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Core.Models;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Text;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LPSC.Controllers
{
    /// <summary>
    /// Controller for handling blog routing and automatic slug generation
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class BlogController : ControllerBase
    {
        private readonly IContentService _contentService;
        private readonly IContentTypeService _contentTypeService;
        private readonly ILogger<BlogController> _logger;
        private readonly IUmbracoContextAccessor _umbracoContextAccessor;
        private readonly IMediaService _mediaService;

        public BlogController(
            IContentService contentService,
            IContentTypeService contentTypeService,
            ILogger<BlogController> logger,
            IUmbracoContextAccessor umbracoContextAccessor,
            IMediaService mediaService)
        {
            _contentService = contentService;
            _contentTypeService = contentTypeService;
            _logger = logger;
            _umbracoContextAccessor = umbracoContextAccessor;
            _mediaService = mediaService;
        }

        /// <summary>
        /// Sets a blog post as the featured/main header blog (only one can be active)
        /// </summary>
        [HttpPost("{id}/set-featured")]
        public IActionResult SetFeaturedBlog(int id)
        {
            try
            {
                // First, remove featured status from all other blogs
                var blogPostContentType = _contentTypeService.Get("blogPost");
                if (blogPostContentType == null)
                {
                    return BadRequest(new { message = "BlogPost content type not found" });
                }

                var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, filter: null!);

                // Remove featured from all blogs
                foreach (var blog in allBlogs)
                {
                    if (blog.HasProperty("isFeatured") && blog.GetValue<bool>("isFeatured"))
                    {
                        blog.SetValue("isFeatured", false);
                        _contentService.SaveAndPublish(blog);
                    }
                }

                // Set the current blog as featured
                var targetBlog = _contentService.GetById(id);
                if (targetBlog == null || targetBlog.ContentType.Alias != "blogPost")
                {
                    return NotFound(new { message = "Blog post not found" });
                }

                targetBlog.SetValue("isFeatured", true);
                var result = _contentService.SaveAndPublish(targetBlog);

                if (result.Success)
                {
                    return Ok(new { message = "Blog post set as featured successfully", id = id });
                }
                else
                {
                    return BadRequest(new { message = "Failed to set blog as featured", errors = result.EventMessages });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting featured blog");
                return StatusCode(500, new { message = "An error occurred while setting featured blog" });
            }
        }

        /// <summary>
        /// Gets the currently featured blog post
        /// </summary>
        [HttpGet("featured")]
        public IActionResult GetFeaturedBlog()
        {
            try
            {
                var blogPostContentType = _contentTypeService.Get("blogPost");
                if (blogPostContentType == null)
                {
                    return BadRequest(new { message = "BlogPost content type not found" });
                }

                var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, filter: null!);
                var featuredBlog = allBlogs
                    .Where(x => x.Published && x.HasProperty("isFeatured") && x.GetValue<bool>("isFeatured"))
                    .FirstOrDefault();

                if (featuredBlog == null)
                {
                    return NotFound(new { message = "No featured blog found" });
                }

                var response = new
                {
                    id = featuredBlog.Id,
                    titleEn = featuredBlog.GetValue<string>("title", "en-US") ?? "",
                    titleEs = featuredBlog.GetValue<string>("title", "es-MX") ?? "",
                    contentEn = ProcessContentMediaUrls(featuredBlog.GetValue<string>("content", "en-US") ?? ""),
                    contentEs = ProcessContentMediaUrls(featuredBlog.GetValue<string>("content", "es-MX") ?? ""),
                    featuredImage = ResolveMediaDetails(featuredBlog.GetValue<string>("featuredImage") ?? ""),
                    publishDate = featuredBlog.GetValue<DateTime>("publishDate"),
                    // Use English slug as primary
                    slug = featuredBlog.GetValue<string>("blogSlug", "en-US") ?? "",
                    slugEn = featuredBlog.GetValue<string>("blogSlug", "en-US") ?? "",
                    slugEs = featuredBlog.GetValue<string>("blogSlug", "es-MX") ?? "",
                    isFeatured = true,
                    url = $"/blog/{featuredBlog.GetValue<string>("blogSlug", "en-US") ?? ""}/",
                    urls = new
                    {
                        english = $"/blog/{featuredBlog.GetValue<string>("blogSlug", "en-US") ?? ""}/",
                        spanish = $"/es/blog/{featuredBlog.GetValue<string>("blogSlug", "en-US") ?? ""}/"
                    }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving featured blog");
                return StatusCode(500, new { message = "An error occurred while retrieving featured blog" });
            }
        }

        /// <summary>
        /// Creates a new blog post with automatic slug generation
        /// </summary>
        /// <param name="request">Blog creation request</param>
        /// <returns>Blog post details with generated URLs</returns>
        [HttpPost("create")]
        public IActionResult CreateBlogPost([FromBody] CreateBlogRequest request)
        {
            try
            {
                // Find the blog root container
                var blogRoot = _contentService.GetRootContent().FirstOrDefault(x => x.ContentType.Alias == "blogRoot");
                if (blogRoot == null)
                {
                    return BadRequest(new { message = "Blog root container not found" });
                }

                // If this blog should be featured, remove featured from all others first
                if (request.IsFeatured)
                {
                    var blogPostContentType = _contentTypeService.Get("blogPost");
                    if (blogPostContentType != null)
                    {
                        var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, filter: null!);
                        foreach (var blog in allBlogs)
                        {
                            if (blog.HasProperty("isFeatured") && blog.GetValue<bool>("isFeatured"))
                            {
                                blog.SetValue("isFeatured", false);
                                _contentService.SaveAndPublish(blog);
                            }
                        }
                    }
                }

                // Create new blog post
                var blogPost = _contentService.Create(request.Title, blogRoot.Id, "blogPost");

                // Set basic properties
                blogPost.SetValue("publishDate", request.PublishDate ?? DateTime.Now);
                blogPost.SetValue("isFeatured", request.IsFeatured);

                // Set title for both cultures
                if (!string.IsNullOrEmpty(request.Title))
                {
                    blogPost.SetValue("title", request.Title, "en-US");
                    blogPost.SetCultureName(request.Title, "en-US");
                }
                if (!string.IsNullOrEmpty(request.TitleSpanish))
                {
                    blogPost.SetValue("title", request.TitleSpanish, "es-MX");
                    blogPost.SetCultureName(request.TitleSpanish, "es-MX");
                }

                // Set content for both cultures
                if (!string.IsNullOrEmpty(request.Content))
                {
                    blogPost.SetValue("content", request.Content, "en-US");
                }
                if (!string.IsNullOrEmpty(request.ContentSpanish))
                {
                    blogPost.SetValue("content", request.ContentSpanish, "es-MX");
                }

                // Generate automatic slugs for each culture
                var titleForSlugEn = request.Title ?? "untitled";
                var titleForSlugEs = request.TitleSpanish ?? request.Title ?? "sin-titulo";

                var slugEn = GenerateSlug(titleForSlugEn, request.PublishDate ?? DateTime.Now);
                var slugEs = GenerateSlug(titleForSlugEs, request.PublishDate ?? DateTime.Now);

                blogPost.SetValue("blogSlug", slugEn, "en-US");
                blogPost.SetValue("blogSlug", slugEs, "es-MX");

                // Save and publish
                var saveResult = _contentService.SaveAndPublish(blogPost);

                if (saveResult.Success)
                {
                    var response = new
                    {
                        id = blogPost.Id,
                        titleEn = request.Title,
                        titleEs = request.TitleSpanish,
                        urls = new
                        {
                            english = $"/blogs/{slugEn}/",
                            spanish = $"/blogs-es/{slugEs}/"
                        },
                        message = "Blog post created successfully with automatic URLs"
                    };

                    return Ok(response);
                }
                else
                {
                    return BadRequest(new { message = "Failed to create blog post", errors = saveResult.EventMessages });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating blog post");
                return StatusCode(500, new { message = "An error occurred while creating the blog post" });
            }
        }

        /// <summary>
        /// Updates an existing blog post and regenerates slugs if title changed
        /// </summary>
        [HttpPut("{id}")]
        public IActionResult UpdateBlogPost(int id, [FromBody] UpdateBlogRequest request)
        {
            try
            {
                var blogPost = _contentService.GetById(id);
                if (blogPost == null || blogPost.ContentType.Alias != "blogPost")
                {
                    return NotFound(new { message = "Blog post not found" });
                }

                // Update properties
                var publishDate = request.PublishDate ?? blogPost.GetValue<DateTime>("publishDate");

                if (!string.IsNullOrEmpty(request.Title))
                {
                    blogPost.SetValue("title", request.Title, "en-US");
                    var slug = GenerateSlug(request.Title, publishDate);
                    blogPost.SetValue("blogSlug", slug, "en-US");
                    blogPost.SetCultureName(request.Title, "en-US");
                }

                if (!string.IsNullOrEmpty(request.TitleSpanish))
                {
                    blogPost.SetValue("title", request.TitleSpanish, "es-MX");
                    var slugSpanish = GenerateSlug(request.TitleSpanish, publishDate);
                    blogPost.SetValue("blogSlug", slugSpanish, "es-MX");
                    blogPost.SetCultureName(request.TitleSpanish, "es-MX");
                }

                if (!string.IsNullOrEmpty(request.Content))
                {
                    blogPost.SetValue("content", request.Content, "en-US");
                }

                if (!string.IsNullOrEmpty(request.ContentSpanish))
                {
                    blogPost.SetValue("content", request.ContentSpanish, "es-MX");
                }

                if (request.PublishDate.HasValue)
                {
                    blogPost.SetValue("publishDate", request.PublishDate.Value);
                }

                // Handle featured status
                if (request.IsFeatured.HasValue)
                {
                    if (request.IsFeatured.Value)
                    {
                        // If setting as featured, remove featured from all other blogs first
                        var blogPostContentType = _contentTypeService.Get("blogPost");
                        if (blogPostContentType != null)
                        {
                            var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, filter: null!);
                            foreach (var blog in allBlogs.Where(b => b.Id != id))
                            {
                                if (blog.HasProperty("isFeatured") && blog.GetValue<bool>("isFeatured"))
                                {
                                    blog.SetValue("isFeatured", false);
                                    _contentService.SaveAndPublish(blog);
                                }
                            }
                        }
                    }
                    blogPost.SetValue("isFeatured", request.IsFeatured.Value);
                }

                var saveResult = _contentService.SaveAndPublish(blogPost);

                if (saveResult.Success)
                {
                    return Ok(new { message = "Blog post updated successfully" });
                }
                else
                {
                    return BadRequest(new { message = "Failed to update blog post", errors = saveResult.EventMessages });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating blog post");
                return StatusCode(500, new { message = "An error occurred while updating the blog post" });
            }
        }

        /// <summary>
        /// Generates a URL-friendly slug from a title with publish date and hash for uniqueness
        /// </summary>
        /// <param name="title">The title to convert to a slug</param>
        /// <param name="publishDate">The publish date to include in the slug</param>
        /// <returns>URL-friendly unique slug</returns>
        private string GenerateSlug(string title, DateTime publishDate)
        {
            if (string.IsNullOrEmpty(title))
                title = "untitled";

            // Convert to lowercase
            string slug = title.ToLowerInvariant();

            // Remove diacritics (accents)
            slug = RemoveDiacritics(slug);

            // Replace spaces and special characters with hyphens
            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = Regex.Replace(slug, @"\s+", "-");
            slug = Regex.Replace(slug, @"-+", "-");

            // Remove leading/trailing hyphens
            slug = slug.Trim('-');

            // Limit title part to reasonable length
            if (slug.Length > 40)
            {
                slug = slug.Substring(0, 40).TrimEnd('-');
            }

            // Add publish date (YYYY-MM-DD format)
            string dateSlug = publishDate.ToString("yyyy-MM-dd");

            // Generate 4-character hash for uniqueness
            string hashInput = $"{title}-{publishDate:yyyy-MM-dd-HH-mm-ss}-{Guid.NewGuid().ToString()[..8]}";
            string hash = GenerateHash(hashInput);

            // Combine: title-date-hash
            return $"{slug}-{dateSlug}-{hash}";
        }

        /// <summary>
        /// Generates a 4-character hash from input string
        /// </summary>
        /// <param name="input">Input string to hash</param>
        /// <returns>4-character hash</returns>
        private string GenerateHash(string input)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                return Convert.ToHexString(hash)[..4].ToLowerInvariant();
            }
        }

        /// <summary>
        /// Removes diacritics (accent marks) from text
        /// </summary>
        private string RemoveDiacritics(string text)
        {
            var normalizedString = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }

            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// Processes content to resolve media URLs in img tags
        /// </summary>
        private string ProcessContentMediaUrls(string content)
        {
            if (string.IsNullOrEmpty(content))
                return content;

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
        private string ResolveMediaDetails(string featuredImageJson)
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
                        var mediaKeyString = reference["mediaKey"].ToString();
                        if (Guid.TryParse(mediaKeyString, out var mediaKey))
                        {
                            // Get the media item from the media service
                            var mediaItem = _mediaService.GetById(mediaKey);
                            if (mediaItem != null)
                            {
                                // Get the published media content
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
                return featuredImageJson; // Return original if resolution fails
            }
        }

        /// <summary>
        /// Gets all blog posts with their URLs
        /// Respects Accept-Language header for optimized response
        /// </summary>
        [HttpGet]
        public IActionResult GetBlogPosts()
        {
            try
            {
                // Check Accept-Language header to optimize response
                var acceptLanguage = Request.Headers["Accept-Language"].ToString().ToLower();
                var preferSpanish = acceptLanguage.Contains("es");
                var blogPostContentType = _contentTypeService.Get("blogPost");
                if (blogPostContentType == null)
                {
                    return BadRequest(new { message = "BlogPost content type not found" });
                }

                var allContent = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, null!);
                var blogPosts = allContent
                    .Where(x => x.Published)
                    .Select(x => {
                        var englishSlug = x.GetValue<string>("blogSlug", "en-US") ?? "";

                        return new
                        {
                            id = x.Id,
                            // Always return both language versions for instant switching
                            titleEn = x.GetValue<string>("title", "en-US") ?? "",
                            titleEs = x.GetValue<string>("title", "es-MX") ?? "",
                            contentEn = ProcessContentMediaUrls(x.GetValue<string>("content", "en-US") ?? ""),
                            contentEs = ProcessContentMediaUrls(x.GetValue<string>("content", "es-MX") ?? ""),

                            // Primary fields based on locale preference (for backwards compatibility)
                            title = preferSpanish
                                ? (x.GetValue<string>("title", "es-MX") ?? x.GetValue<string>("title", "en-US") ?? "")
                                : (x.GetValue<string>("title", "en-US") ?? x.GetValue<string>("title", "es-MX") ?? ""),
                            content = preferSpanish
                                ? ProcessContentMediaUrls(x.GetValue<string>("content", "es-MX") ?? x.GetValue<string>("content", "en-US") ?? "")
                                : ProcessContentMediaUrls(x.GetValue<string>("content", "en-US") ?? x.GetValue<string>("content", "es-MX") ?? ""),

                            featuredImage = ResolveMediaDetails(x.GetValue<string>("featuredImage") ?? ""),
                            publishDate = x.GetValue<DateTime>("publishDate"),

                            // Use English slug as the primary slug for SEO consistency
                            slug = englishSlug,
                            slugEn = englishSlug,
                            slugEs = x.GetValue<string>("blogSlug", "es-MX") ?? "",

                            isFeatured = x.HasProperty("isFeatured") && x.GetValue<bool>("isFeatured"),

                            // URL structure with consistent English slug
                            url = $"/blog/{englishSlug}/",
                            urls = new
                            {
                                english = $"/blog/{englishSlug}/",
                                spanish = $"/es/blog/{englishSlug}/"
                            },

                            // Metadata for language switching
                            currentLocale = preferSpanish ? "es-mx" : "en-us",
                            availableLanguages = new[] { "en-us", "es-mx" }
                        };
                    })
                    .OrderByDescending(x => x.isFeatured)
                    .ThenByDescending(x => x.publishDate)
                    .ToList();

                return Ok(blogPosts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving blog posts");
                return StatusCode(500, new { message = "An error occurred while retrieving blog posts" });
            }
        }
    }

    /// <summary>
    /// Request model for creating a new blog post
    /// </summary>
    public class CreateBlogRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? TitleSpanish { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? ContentSpanish { get; set; }
        public DateTime? PublishDate { get; set; }
        public bool IsFeatured { get; set; } = false;
    }

    /// <summary>
    /// Request model for updating a blog post
    /// </summary>
    public class UpdateBlogRequest
    {
        public string? Title { get; set; }
        public string? TitleSpanish { get; set; }
        public string? Content { get; set; }
        public string? ContentSpanish { get; set; }
        public DateTime? PublishDate { get; set; }
        public bool? IsFeatured { get; set; }
    }
}