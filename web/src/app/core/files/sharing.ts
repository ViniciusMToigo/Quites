import { Injectable } from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { Directory, Filesystem } from '@capacitor/filesystem';
import { Share } from '@capacitor/share';

/** What happened when sharing: the share sheet opened, or the link was copied instead. */
export type ShareOutcome = 'shared' | 'copied' | 'cancelled';

/**
 * Sharing and saving across platforms: the phone's share sheet in the Android app (Capacitor) and in
 * mobile browsers (Web Share API), the clipboard or a download elsewhere.
 */
@Injectable({ providedIn: 'root' })
export class Sharing {
  /** Opens the share sheet (WhatsApp, Telegram…) with a link; copies it where there is none. */
  async shareLink(title: string, text: string, url: string): Promise<ShareOutcome> {
    try {
      if (Capacitor.isNativePlatform()) {
        await Share.share({ title, text, url, dialogTitle: title });
        return 'shared';
      }
      if (typeof navigator.share === 'function') {
        await navigator.share({ title, text, url });
        return 'shared';
      }
    } catch (error) {
      // Closing the share sheet without picking an app is not an error.
      if (isCancel(error)) {
        return 'cancelled';
      }
    }
    await navigator.clipboard.writeText(`${text} ${url}`);
    return 'copied';
  }

  /**
   * Gives the user a file: a download in the browser; in the app, the share sheet (to save it to
   * Files or Drive, or send it), since a WebView can't download.
   */
  async saveFile(blob: Blob, fileName: string): Promise<void> {
    if (Capacitor.isNativePlatform()) {
      const written = await Filesystem.writeFile({
        path: fileName,
        data: await toBase64(blob),
        directory: Directory.Cache,
      });
      try {
        await Share.share({ title: fileName, files: [written.uri] });
      } catch (error) {
        if (!isCancel(error)) throw error;
      }
      return;
    }

    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 30_000);
  }
}

function isCancel(error: unknown): boolean {
  const message = error instanceof Error ? error.message : String(error);
  return (error instanceof DOMException && error.name === 'AbortError') || /cancel/i.test(message);
}

/** The blob as base64 without the "data:…;base64," prefix (what the Filesystem plugin takes). */
function toBase64(blob: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '');
    reader.onerror = () => reject(reader.error);
    reader.readAsDataURL(blob);
  });
}
