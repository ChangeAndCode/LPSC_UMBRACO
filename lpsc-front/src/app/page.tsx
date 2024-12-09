// src/app/page.tsx
import  Content  from '@/components/Content'
import { UmbracoApi } from '@/lib/api'

// Need to use Server Components for initial data fetching
export default async function Home() {
  try {
    const content = await UmbracoApi.getContent('home')
    
    return <Content content={content} />
  } catch (error) {
    return <div className="p-6 text-red-500">Error loading content</div>
  }
}