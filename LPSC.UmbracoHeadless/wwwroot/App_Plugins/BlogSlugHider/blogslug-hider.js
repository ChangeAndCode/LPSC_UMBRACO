angular.module("umbraco").run(function ($rootScope) {
    
    // Listen for route changes to detect when we're on a blog post edit page
    $rootScope.$on('$routeChangeSuccess', function (event, current) {
        
        // Check if we're editing a blog post
        if (current && current.params && current.params.id && 
            (current.originalPath.indexOf('/content/edit/') > -1 || current.originalPath.indexOf('/content/content/edit/') > -1)) {
            
            // Wait a bit for the page to load
            setTimeout(function() {
                hideBlogSlugFields();
            }, 1000);
        }
    });
    
    // Function to hide blogSlug fields
    function hideBlogSlugFields() {
        // Look for blogSlug property groups and hide them
        var blogSlugElements = document.querySelectorAll('[data-element="property-blogSlug"], [data-element="property-blogslug"]');
        
        blogSlugElements.forEach(function(element) {
            if (element) {
                element.style.display = 'none';
                console.log('Hidden blogSlug field');
            }
        });
        
        // Alternative selector - look for elements containing "blogSlug" in various forms
        var allPropertyGroups = document.querySelectorAll('[data-element^="property-"]');
        allPropertyGroups.forEach(function(element) {
            var elementName = element.getAttribute('data-element');
            if (elementName && elementName.toLowerCase().includes('blogslug')) {
                element.style.display = 'none';
                console.log('Hidden blogSlug field via alternative selector');
            }
        });
        
        // Another approach - look for labels containing "blogSlug"
        var labels = document.querySelectorAll('label');
        labels.forEach(function(label) {
            if (label.textContent && label.textContent.toLowerCase().includes('blogslug')) {
                var propertyGroup = label.closest('.umb-property');
                if (propertyGroup) {
                    propertyGroup.style.display = 'none';
                    console.log('Hidden blogSlug field via label selector');
                }
            }
        });
    }
    
    // Also run the hiding function when the DOM changes (for dynamic content)
    var observer = new MutationObserver(function(mutations) {
        mutations.forEach(function(mutation) {
            if (mutation.type === 'childList' && mutation.addedNodes.length > 0) {
                // Check if we're on a content edit page
                if (window.location.href.indexOf('/content/edit/') > -1 || 
                    window.location.href.indexOf('/content/content/edit/') > -1) {
                    setTimeout(hideBlogSlugFields, 500);
                }
            }
        });
    });
    
    // Start observing
    observer.observe(document.body, {
        childList: true,
        subtree: true
    });
    
    console.log('Blog Slug Hider initialized');
});