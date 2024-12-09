import { UmbracoContent } from '@/types/umbraco';

const UMBRACO_API_URL = 'http://localhost:3177/umbraco/delivery/api/v2';

export class UmbracoApi {
  static async getContent(path: string): Promise<UmbracoContent> {
    try {
      const response = await fetch(`${UMBRACO_API_URL}/content/item/${path}`, {
        headers: {
          'Accept': 'application/json'
        }
      });

      if (!response.ok) {
        throw new Error(`API Error: ${response.status}`);
      }

      return await response.json();
    } catch (error) {
      console.error('Failed to fetch content:', error);
      throw error;
    }
  }
}