package com.babyops.dharohar.speech;

import android.app.Activity;
import android.os.Bundle;
import android.speech.tts.TextToSpeech;
import android.speech.tts.UtteranceProgressListener;

import java.util.Locale;

/**
 * On-device text to speech for guide answers when there is no recorded audio.
 * Callbacks go to a Unity AndroidJavaProxy.
 */
public final class TtsBridge {

    public interface Listener {
        void onInit(boolean ok);
        void onDone(String utteranceId);
        void onError(String utteranceId);
    }

    private static TextToSpeech tts;
    private static boolean ready;

    private TtsBridge() { }

    public static void init(final Activity activity, final Listener listener) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                if (tts != null) {
                    listener.onInit(ready);
                    return;
                }
                tts = new TextToSpeech(activity.getApplicationContext(), new TextToSpeech.OnInitListener() {
                    @Override public void onInit(int status) {
                        ready = status == TextToSpeech.SUCCESS;
                        listener.onInit(ready);
                    }
                });
                tts.setOnUtteranceProgressListener(new UtteranceProgressListener() {
                    @Override public void onStart(String id) { }
                    @Override public void onDone(String id) { listener.onDone(id); }
                    @Override public void onError(String id) { listener.onError(id); }
                });
            }
        });
    }

    /** True if the engine has a voice for this language tag (for example hi-IN). */
    public static boolean supports(String languageTag) {
        if (tts == null || !ready) return false;
        int r = tts.isLanguageAvailable(Locale.forLanguageTag(languageTag));
        return r >= TextToSpeech.LANG_AVAILABLE;
    }

    public static boolean speak(String text, String languageTag, String utteranceId) {
        if (tts == null || !ready) return false;
        if (tts.setLanguage(Locale.forLanguageTag(languageTag)) < TextToSpeech.LANG_AVAILABLE) return false;
        return tts.speak(text, TextToSpeech.QUEUE_FLUSH, new Bundle(), utteranceId) == TextToSpeech.SUCCESS;
    }

    public static void stop() {
        if (tts != null) tts.stop();
    }
}
