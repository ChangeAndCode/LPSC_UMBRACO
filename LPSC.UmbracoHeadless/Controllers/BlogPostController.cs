using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Core.Web;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Umbraco.Extensions;

namespace LPSC.Controllers
{
    /// <summary>
    /// Route hijacking controller for blog post rendering
    /// This handles the actual routing for individual blog posts
    /// </summary>
    public class BlogPostController : RenderController
    {
        public BlogPostController(
            ILogger<RenderController> logger,
            ICompositeViewEngine compositeViewEngine,
            IUmbracoContextAccessor umbracoContextAccessor)
            : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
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
                var response = new
                {
                    id = blogPost.Id,
                    title = blogPost.Value<string>("title"),
                    content = blogPost.Value<string>("content"),
                    publishDate = blogPost.Value<DateTime>("publishDate"),
                    featuredImage = blogPost.Value<string>("featuredImage"),
                    slug = blogPost.Value<string>("blogSlug"),
                    culture = blogPost.GetCultureFromDomains(),
                    url = blogPost.Url(),
                    absoluteUrl = blogPost.Url(mode: UrlMode.Absolute)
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
            var children = blogRoot.Children ?? Enumerable.Empty<IPublishedContent>();
            var blogPosts = children
                .Where(x => x.ContentType.Alias == "blogPost")
                .Where(x => x.IsVisible())
                .OrderByDescending(x => x.Value<DateTime>("publishDate"))
                .Select(post => new
                {
                    id = post.Id,
                    title = post.Value<string>("title"),
                    publishDate = post.Value<DateTime>("publishDate"),
                    slug = post.Value<string>("blogSlug"),
                    url = post.Url(),
                    absoluteUrl = post.Url(mode: UrlMode.Absolute),
                    excerpt = TruncateContent(post.Value<string>("content") ?? "", 150)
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