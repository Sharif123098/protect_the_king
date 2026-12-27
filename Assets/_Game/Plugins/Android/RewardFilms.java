package com.protecttheking.ads;

import android.app.Activity;
import android.os.SystemClock;
import android.util.Log;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.unity3d.player.UnityPlayer;

/** Fetches Google's reward films and shows them. Films.cs is the only one that calls it, and hears the answers in Films.Told. */
public final class RewardFilms {
    private static final String TAG = "PTK film";
    private static final long KEEPS = 50 * 60 * 1000; // a film is good for an hour

    private static String unit, listener;
    private static boolean begun, awake, loading, rewarded;
    private static RewardedAd film;
    private static long loadedAt;

    private RewardFilms() { }

    /** unit: the id of the place for films. listener: the object in Unity that hears "ready", "none ...", "failed ...", "shown", "closed yes", "closed no". */
    public static void begin(String unitId, String listenerName) {
        unit = unitId;
        listener = listenerName;
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) { tell("none no activity"); return; }
        if (begun) { fetch(); return; }
        begun = true;
        // This takes a moment, so the game does not wait for it.
        new Thread(() -> {
            try {
                MobileAds.initialize(activity, status -> activity.runOnUiThread(() -> { awake = true; load(); }));
            } catch (Throwable e) {
                begun = false;
                tell("none " + e);
            }
        }, "Reward films").start();
    }

    /** Fetches the next one, if there is none yet. */
    public static void fetch() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity != null && awake) activity.runOnUiThread(RewardFilms::load);
    }

    private static void load() {
        if (loading) return;
        if (film != null && SystemClock.elapsedRealtime() - loadedAt < KEEPS) { tell("ready"); return; }
        film = null;
        loading = true;
        RewardedAd.load(UnityPlayer.currentActivity, unit, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
            @Override public void onAdLoaded(RewardedAd ad) {
                loading = false;
                film = ad;
                loadedAt = SystemClock.elapsedRealtime();
                tell("ready");
            }

            @Override public void onAdFailedToLoad(LoadAdError error) {
                loading = false;
                film = null;
                int code = error.getCode();
                tell((code == AdRequest.ERROR_CODE_NETWORK_ERROR ? "none offline " : code == AdRequest.ERROR_CODE_NO_FILL ? "none empty " : "none ") + code + " " + error.getMessage());
            }
        });
    }

    public static void show() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) { tell("failed no activity"); return; }
        activity.runOnUiThread(() -> {
            final RewardedAd now = film;
            film = null;
            rewarded = false;
            if (now == null) { tell("failed nothing loaded"); load(); return; }
            now.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdShowedFullScreenContent() { tell("shown"); }

                @Override public void onAdDismissedFullScreenContent() {
                    tell(rewarded ? "closed yes" : "closed no");
                    load();
                }

                @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                    tell("failed " + error.getCode() + " " + error.getMessage());
                    load();
                }
            });
            now.show(activity, reward -> rewarded = true);
        });
    }

    private static void tell(String words) {
        Log.i(TAG, words);
        UnityPlayer.UnitySendMessage(listener, "Told", words);
    }
}
