using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Models;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Text;

namespace LPSC.Notifications
{
    /// <summary>
    /// Handles blog posts saved in backoffice: generates automatic slugs and manages featured status
    /// </summary>
    public class BlogFeaturedNotificationHandler : INotificationHandler<ContentSavingNotification>, INotificationHandler<ContentSavedNotification>
    {
        private readonly IContentService _contentService;
        private readonly IContentTypeService _contentTypeService;
        private readonly ILogger<BlogFeaturedNotificationHandler> _logger;

        public BlogFeaturedNotificationHandler(
            IContentService contentService,
            IContentTypeService contentTypeService,
            ILogger<BlogFeaturedNotificationHandler> logger)
        {
            _contentService = contentService;
            _contentTypeService = contentTypeService;
            _logger = logger;
        }

        public void Handle(ContentSavingNotification notification)
        {
            foreach (var content in notification.SavedEntities)
            {
                // Only process blog posts
                if (content.ContentType.Alias != "blogPost")
                    continue;

                try
                {
                    // Set document name from title if title exists
                    SetDocumentNameFromTitle(content);
                    
                    // Generate automatic slugs if they're missing
                    GenerateAutoSlugIfMissing(content);

                    // Handle featured blog logic
                    if (content.HasProperty("isFeatured") && content.GetValue<bool>("isFeatured"))
                    {
                        // Find all other blog posts and deactivate their featured status
                        var blogPostContentType = _contentTypeService.Get("blogPost");
                        if (blogPostContentType != null)
                        {
                            var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var _, null!);

                            foreach (var otherBlog in allBlogs.Where(b => b.Id != content.Id && b.GetValue<bool>("isFeatured")))
                            {
                                otherBlog.SetValue("isFeatured", false);
                                _contentService.Save(otherBlog);
                                _logger.LogInformation("Deactivated featured status for blog {BlogId} because blog {NewFeaturedId} was set as featured", otherBlog.Id, content.Id);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error handling blog post save");
                }
            }
        }

        public void Handle(ContentSavedNotification notification)
        {
            foreach (var content in notification.SavedEntities)
            {
                // Only process blog posts
                if (content.ContentType.Alias != "blogPost")
                    continue;

                try
                {
                    // Check if we need to update slugs after save (when title is fully committed)
                    var publishDate = content.GetValue<DateTime>("publishDate");

                    // Get title from any available culture
                    var titleEn = content.GetValue<string>("title", "en-US");
                    var titleEs = content.GetValue<string>("title", "es-MX");
                    var primaryTitle = !string.IsNullOrEmpty(titleEn) ? titleEn : titleEs;

                    if (!string.IsNullOrEmpty(primaryTitle))
                    {
                        // Update document name if it doesn't match title
                        if (content.Name != primaryTitle)
                        {
                            content.Name = primaryTitle;
                            _logger.LogInformation("Updated document name to '{Title}' for blog {BlogId}", primaryTitle, content.Id);
                        }
                    }

                    // Check if slugs need generation for each culture
                    var cultures = new[] { "en-US", "es-MX" };
                    bool needsResave = false;

                    foreach (var culture in cultures)
                    {
                        var existingSlug = content.GetValue<string>("blogSlug", culture);
                        if (string.IsNullOrEmpty(existingSlug))
                        {
                            // Get title for this culture
                            var title = content.GetValue<string>("title", culture);
                            if (string.IsNullOrEmpty(title))
                            {
                                // Use title from other culture as fallback
                                var otherCulture = culture == "en-US" ? "es-MX" : "en-US";
                                title = content.GetValue<string>("title", otherCulture);
                            }

                            if (!string.IsNullOrEmpty(title))
                            {
                                var slug = GenerateSlug(title, publishDate);
                                content.SetValue("blogSlug", slug, culture);
                                _logger.LogInformation("Generated automatic slug '{Slug}' for blog {BlogId} in culture {Culture}", slug, content.Id, culture);
                                needsResave = true;
                            }
                        }
                    }

                    // If we generated slugs, save the content
                    if (needsResave)
                    {
                        _contentService.Save(content);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error handling blog post after save");
                }
            }
        }

        /// <summary>
        /// Sets the document name (node name) from the title property
        /// </summary>
        private void SetDocumentNameFromTitle(IContent content)
        {
            // Try to get English title first, then Spanish, then generic
            var title = content.GetValue<string>("title", "en-US");
            if (string.IsNullOrEmpty(title))
            {
                title = content.GetValue<string>("title", "es-MX");
            }
            if (string.IsNullOrEmpty(title))
            {
                title = content.GetValue<string>("title");
            }

            if (!string.IsNullOrEmpty(title))
            {
                content.Name = title;
                _logger.LogInformation("Set document name to '{Title}' for blog {BlogId}", title, content.Id);
            }
        }

        /// <summary>
        /// Generates automatic slugs for blog posts if they're missing
        /// </summary>
        private void GenerateAutoSlugIfMissing(IContent content)
        {
            var publishDate = content.GetValue<DateTime>("publishDate");

            // Check if slugs are missing for any culture
            var cultures = new[] { "en-US", "es-MX" };

            foreach (var culture in cultures)
            {
                var existingSlug = content.GetValue<string>("blogSlug", culture);
                if (string.IsNullOrEmpty(existingSlug))
                {
                    // Get title for this culture, fallback to other culture if needed
                    var title = content.GetValue<string>("title", culture);
                    if (string.IsNullOrEmpty(title))
                    {
                        // Try to get title from the other culture
                        var otherCulture = culture == "en-US" ? "es-MX" : "en-US";
                        title = content.GetValue<string>("title", otherCulture);
                    }

                    // If still no title, try without culture (for backward compatibility)
                    if (string.IsNullOrEmpty(title))
                    {
                        title = content.GetValue<string>("title");
                    }

                    if (!string.IsNullOrEmpty(title))
                    {
                        var slug = GenerateSlug(title, publishDate);
                        content.SetValue("blogSlug", slug, culture);
                        _logger.LogInformation("Generated automatic slug '{Slug}' for blog {BlogId} in culture {Culture}", slug, content.Id, culture);
                    }
                }
            }
        }

        /// <summary>
        /// Generates a URL-friendly slug from a title with publish date and hash for uniqueness
        /// </summary>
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
    }
}