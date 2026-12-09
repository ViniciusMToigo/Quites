import type { CapacitorConfig } from '@capacitor/cli';

/**
 * Capacitor packages the Angular build (webDir) as a native Android and iOS app.
 *
 * DEVELOPMENT SETTINGS: during development the APIs run on plain HTTP on the developer's
 * machine. On Android, the app is served from http://localhost (androidScheme) and cleartext
 * traffic is allowed, so the Web View can call http://10.0.2.2:5080. Before a store release,
 * the APIs move to HTTPS and both settings below are removed.
 */
const config: CapacitorConfig = {
  appId: 'dev.racha.app',
  appName: 'Racha',
  webDir: 'dist/web/browser',
  server: {
    androidScheme: 'http',
    cleartext: true,
  },
  plugins: {
    // The launch screen stays up until the web app hides it, when the opening animation starts
    // (src/app/core/opening/opening-animation.ts). This avoids a blank screen while it loads.
    SplashScreen: {
      launchAutoHide: false,
    },
  },
};

export default config;
