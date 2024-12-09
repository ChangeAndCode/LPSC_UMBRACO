import { useState, useEffect } from 'react';
import { UmbracoApi } from '@/lib/api';
import { UmbracoContent, ApiResponse } from '@/types/umbraco';

export function useUmbracoContent(path: string): ApiResponse<UmbracoContent> {
  const [data, setData] = useState<UmbracoContent | undefined>(undefined);
  const [error, setError] = useState<string | undefined>(undefined);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    const fetchContent = async () => {
      try {
        setIsLoading(true);
        const content = await UmbracoApi.getContent(path);
        setData(content);
        setError(undefined);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'An error occurred');
        setData(undefined);
      } finally {
        setIsLoading(false);
      }
    };

    fetchContent();
  }, [path]);

  return { data, error, isLoading };
}