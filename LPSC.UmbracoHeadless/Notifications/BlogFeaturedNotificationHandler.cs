using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Microsoft.Extensions.Logging;

namespace LPSC.Notifications
{
    /// <summary>
    /// Automatically deactivates other featured blogs when one is set as featured in backoffice
    /// </summary>
    public class BlogFeaturedNotificationHandler : INotificationHandler<ContentSavingNotification>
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
                // Only process blog posts that are being set as featured
                if (content.ContentType.Alias != "blogPost" || 
                    !content.HasProperty("isFeatured") || 
                    !content.GetValue<bool>("isFeatured"))
                    continue;

                try
                {
                    // Find all other blog posts and deactivate their featured status
                    var blogPostContentType = _contentTypeService.Get("blogPost");
                    if (blogPostContentType == null) continue;

                    var allBlogs = _contentService.GetPagedOfType(blogPostContentType.Id, 0, int.MaxValue, out var _, null);

                    foreach (var otherBlog in allBlogs.Where(b => b.Id != content.Id && b.GetValue<bool>("isFeatured")))
                    {
                        otherBlog.SetValue("isFeatured", false);
                        _contentService.Save(otherBlog);
                        _logger.LogInformation("Deactivated featured status for blog {BlogId} because blog {NewFeaturedId} was set as featured", otherBlog.Id, content.Id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error enforcing single featured blog rule");
                }
            }
        }
    }
}