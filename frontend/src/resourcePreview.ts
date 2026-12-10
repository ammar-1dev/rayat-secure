/** Enforce the preview limit on actual bytes, including chunked responses without Content-Length. */
export async function boundedPreview(response: Response, maxBytes: number): Promise<Blob | null> {
  const length = Number(response.headers.get('content-length'));
  if (Number.isFinite(length) && length > maxBytes) { await response.body?.cancel(); return null; }
  if (!response.body) return new Blob([], { type: response.headers.get('content-type') || '' });
  const reader = response.body.getReader(), parts: ArrayBuffer[] = []; let bytes = 0;
  try {
    while (true) {
      const { done, value } = await reader.read(); if (done) break;
      bytes += value.byteLength;
      if (bytes > maxBytes) { await reader.cancel(); return null; }
      // Own only the bytes in this chunk; do not retain a large shared backing buffer.
      parts.push(value.slice().buffer);
    }
    return new Blob(parts, { type: response.headers.get('content-type') || '' });
  } finally { reader.releaseLock(); }
}
