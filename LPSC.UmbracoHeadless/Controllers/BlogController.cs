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

        public BlogController(
            IContentService contentService, 
            IContentTypeService contentTypeService,
            ILogger<BlogController> logger)
        {
            _contentService = contentService;
            _contentTypeService = contentTypeService;
            _logger = logger;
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
                    title = featuredBlog.GetValue<string>("title") ?? "",
                    content = featuredBlog.GetValue<string>("content") ?? "",
                    publishDate = featuredBlog.GetValue<DateTime>("publishDate"),
                    slugEn = featuredBlog.GetValue<string>("blogSlug", "en-US") ?? "",
                    slugEs = featuredBlog.GetValue<string>("blogSlug", "es-MX") ?? "",
                    isFeatured = true,
                    urls = new
                    {
                        english = $"/blogs/{featuredBlog.GetValue<string>("blogSlug", "en-US") ?? ""}/",
                        spanish = $"/blogs-es/{featuredBlog.GetValue<string>("blogSlug", "es-MX") ?? ""}/"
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
                blogPost.SetValue("title", request.Title);
                blogPost.SetValue("content", request.Content);
                blogPost.SetValue("publishDate", request.PublishDate ?? DateTime.Now);
                blogPost.SetValue("isFeatured", request.IsFeatured);

                // Generate automatic slugs for each culture
                var cultures = new Dictionary<string, string>
                {
                    { "en-US", request.Title },
                    { "es-MX", request.TitleSpanish ?? request.Title }
                };

                foreach (var culture in cultures)
                {
                    var slug = GenerateSlug(culture.Value, request.PublishDate ?? DateTime.Now);
                    blogPost.SetValue("blogSlug", slug, culture.Key);
                    
                    // Set culture-specific titles
                    if (culture.Key == "en-US")
                    {
                        blogPost.SetCultureName(request.Title, culture.Key);
                    }
                    else if (culture.Key == "es-MX" && !string.IsNullOrEmpty(request.TitleSpanish))
                    {
                        blogPost.SetCultureName(request.TitleSpanish, culture.Key);
                    }
                }

                // Save and publish
                var saveResult = _contentService.SaveAndPublish(blogPost);

                if (saveResult.Success)
                {
                    var response = new
                    {
                        id = blogPost.Id,
                        title = request.Title,
                        urls = new
                        {
                            english = $"/blogs/{GenerateSlug(request.Title, request.PublishDate ?? DateTime.Now)}/",
                            spanish = $"/blogs-es/{GenerateSlug(request.TitleSpanish ?? request.Title, request.PublishDate ?? DateTime.Now)}/"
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
                    blogPost.SetValue("title", request.Title);
                    var slug = GenerateSlug(request.Title, publishDate);
                    blogPost.SetValue("blogSlug", slug, "en-US");
                    blogPost.SetCultureName(request.Title, "en-US");
                }

                if (!string.IsNullOrEmpty(request.TitleSpanish))
                {
                    var slugSpanish = GenerateSlug(request.TitleSpanish, publishDate);
                    blogPost.SetValue("blogSlug", slugSpanish, "es-MX");
                    blogPost.SetCultureName(request.TitleSpanish, "es-MX");
                }

                if (!string.IsNullOrEmpty(request.Content))
                {
                    blogPost.SetValue("content", request.Content);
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
        /// Gets all blog posts with their URLs
        /// </summary>
        [HttpGet]
        public IActionResult GetBlogPosts()
        {
            try
            {
                var blogPostContentType = _contentTypeService.Get("blogPost");
                if (blogPostContentType == null)
                {
                    return BadRequest(new { message = "BlogPost content type not found" });
                }

                var allContent = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var totalRecords, null!);
                var blogPosts = allContent
                    .Where(x => x.Published)
                    .Select(x => new
                    {
                        id = x.Id,
                        title = x.GetValue<string>("title") ?? "",
                        content = x.GetValue<string>("content") ?? "",
                        featuredImage = x.GetValue<string>("featuredImage") ?? "",
                        publishDate = x.GetValue<DateTime>("publishDate"),
                        slugEn = x.GetValue<string>("blogSlug", "en-US") ?? "",
                        slugEs = x.GetValue<string>("blogSlug", "es-MX") ?? "",
                        isFeatured = x.HasProperty("isFeatured") && x.GetValue<bool>("isFeatured"),
                        urls = new
                        {
                            english = $"/blogs/{x.GetValue<string>("blogSlug", "en-US") ?? ""}/",
                            spanish = $"/blogs-es/{x.GetValue<string>("blogSlug", "es-MX") ?? ""}/"
                        }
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
        public DateTime? PublishDate { get; set; }
        public bool? IsFeatured { get; set; }
    }
}