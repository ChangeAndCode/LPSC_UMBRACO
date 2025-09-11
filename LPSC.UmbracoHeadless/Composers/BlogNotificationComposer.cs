using LPSC.Notifications;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace LPSC.Composers
{
    /// <summary>
    /// Registers the blog featured notification handler
    /// </summary>
    public class BlogNotificationComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.AddNotificationHandler<ContentSavingNotification, BlogFeaturedNotificationHandler>();
            builder.AddNotificationHandler<ContentSavedNotification, BlogFeaturedNotificationHandler>();
        }
    }
}