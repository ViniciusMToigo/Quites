/** Phone photos are 3-12 MB; receipts read fine at this size, as JPEG, at a few hundred KB. */
const MAX_SIDE = 1600;
const QUALITY = 0.82;

/**
 * Shrinks a photo before upload (longest side at most `maxSide`, 1600 px by default, JPEG). PDFs, small images and anything
 * the browser can't decode are returned as they are.
 */
export async function shrinkImage(file: File, maxSide = MAX_SIDE): Promise<Blob> {
  if (!file.type.startsWith('image/') || file.type === 'image/gif') {
    return file;
  }

  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(file);
  } catch {
    return file;
  }

  const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height));
  if (scale === 1 && file.size <= 1024 * 1024) {
    bitmap.close();
    return file;
  }

  const canvas = document.createElement('canvas');
  canvas.width = Math.round(bitmap.width * scale);
  canvas.height = Math.round(bitmap.height * scale);
  canvas.getContext('2d')!.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();

  const blob = await new Promise<Blob | null>((resolve) =>
    canvas.toBlob(resolve, 'image/jpeg', QUALITY),
  );
  return blob ?? file;
}
