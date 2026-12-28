package com.protecttheking.ads;

import android.app.Activity;
import android.os.SystemClock;
import android.util.Log;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.unity3d.player.UnityPlayer;

/** The ad between two missions. FilmBreak.cs is the only one that calls it, and hears "ready", "none ...", "shown", "closed" and "failed ..." in Films.ToldBreak. */
public final class BreakFilms {
    private static final String TAG = "PTK break";
    private static final long KEEPS = 50 * 60 * 1000; // an ad is good for an hour

    private static String unit, listener;
    private static boolean begun, awake, loading;
    private static InterstitialAd ad;
    private static long loadedAt;

    private BreakFilms() { }

    public static void prepare(String unitId, String listenerName) {
        unit = unitId;
        listener = listenerName;
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) { tell("none no activity"); return; }
        if (begun) { if (awake) activity.runOnUiThread(BreakFilms::load); return; }
        begun = true;
        new Thread(() -> {
            try {
                MobileAds.initialize(activity, status -> activity.runOnUiThread(() -> { awake = true; load(); }));
            } catch (Throwable e) {
                begun = false;
                tell("none " + e);
            }
        }, "Break films").start();
    }

    private static void load() {
        if (loading) return;
        if (ad != null && SystemClock.elapsedRealtime() - loadedAt < KEEPS) { tell("ready"); return; }
        ad = null;
        loading = true;
        InterstitialAd.load(UnityPlayer.currentActivity, unit, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(InterstitialAd one) {
                loading = false;
                ad = one;
                loadedAt = SystemClock.elapsedRealtime();
                tell("ready");
            }

            @Override public void onAdFailedToLoad(LoadAdError error) {
                loading = false;
                ad = null;
                tell("none " + error.getCode() + " " + error.getMessage());
            }
        });
    }

    public static void show() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) { tell("failed no activity"); return; }
        activity.runOnUiThread(() -> {
            final InterstitialAd now = ad;
            ad = null;
            if (now == null) { tell("failed nothing loaded"); return; }
            now.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdShowedFullScreenContent() { tell("shown"); }
                @Override public void onAdDismissedFullScreenContent() { tell("closed"); }
                @Override public void onAdFailedToShowFullScreenContent(AdError error) { tell("failed " + error.getCode() + " " + error.getMessage()); }
            });
            now.show(activity);
        });
    }

    private static void tell(String words) {
        Log.i(TAG, words);
        UnityPlayer.UnitySendMessage(listener, "ToldBreak", words);
    }
}
