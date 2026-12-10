import type { CapacitorConfig } from '@capacitor/cli';

/**
 * Capacitor packages the Angular build (webDir) as a native Android and iOS app.
 *
 * DEVELOPMENT SETTINGS: the deployed APIs use HTTPS, but the local ones (cap:android:local,
 * live reload) run on plain HTTP on the developer's machine. On Android, the app is served from
 * http://localhost (androidScheme) and cleartext traffic is allowed, so the Web View can call
 * http://10.0.2.2:5080. A store release build would remove both settings.
 */
const config: CapacitorConfig = {
  appId: 'dev.quites.app',
  appName: 'Quites',
  webDir: 'dist/web/browser',
  server: {
    androidScheme: 'http',
    cleartext: true,
  },
  plugins: {
    // The web app hides the launch screen when the opening animation starts
    // (src/app/core/opening/opening-animation.ts), so there is no blank screen while it loads.
    // If the web app fails to load, the launch screen still goes away after 3 seconds.
    SplashScreen: {
      launchShowDuration: 3000,
    },
  },
};

export default config;
