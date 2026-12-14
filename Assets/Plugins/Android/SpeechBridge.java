package com.babyops.dharohar.speech;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
import android.speech.RecognitionListener;
import android.speech.RecognizerIntent;
import android.speech.SpeechRecognizer;

import java.util.ArrayList;

/**
 * On-device speech to text for the voice guide (en-IN, hi-IN) with partial results.
 * All SpeechRecognizer calls run on the UI thread; callbacks go to a Unity AndroidJavaProxy.
 */
public final class SpeechBridge {

    /** Implemented in C# by an AndroidJavaProxy. */
    public interface Listener {
        void onReady();
        void onPartial(String text);
        void onResult(String text);
        void onError(int code);
        void onLevel(float rmsDb);
        void onEnd();
    }

    private static SpeechRecognizer recognizer;

    private SpeechBridge() { }

    public static boolean isAvailable(Activity activity) {
        return SpeechRecognizer.isRecognitionAvailable(activity);
    }

    public static void start(final Activity activity, final String languageTag, final Listener listener) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                destroyRecognizer();
                recognizer = SpeechRecognizer.createSpeechRecognizer(activity);
                recognizer.setRecognitionListener(new Bridge(listener));
                Intent intent = new Intent(RecognizerIntent.ACTION_RECOGNIZE_SPEECH);
                intent.putExtra(RecognizerIntent.EXTRA_LANGUAGE_MODEL, RecognizerIntent.LANGUAGE_MODEL_FREE_FORM);
                intent.putExtra(RecognizerIntent.EXTRA_LANGUAGE, languageTag);
                intent.putExtra(RecognizerIntent.EXTRA_LANGUAGE_PREFERENCE, languageTag);
                intent.putExtra(RecognizerIntent.EXTRA_PARTIAL_RESULTS, true);
                intent.putExtra(RecognizerIntent.EXTRA_MAX_RESULTS, 1);
                intent.putExtra(RecognizerIntent.EXTRA_PREFER_OFFLINE, true);
                intent.putExtra(RecognizerIntent.EXTRA_CALLING_PACKAGE, activity.getPackageName());
                recognizer.startListening(intent);
            }
        });
    }

    /** Stops listening and delivers the final result. */
    public static void stop(Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                if (recognizer != null) recognizer.stopListening();
            }
        });
    }

    /** Cancels without a result and frees the recognizer. */
    public static void cancel(Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                destroyRecognizer();
            }
        });
    }

    private static void destroyRecognizer() {
        if (recognizer == null) return;
        recognizer.cancel();
        recognizer.destroy();
        recognizer = null;
    }

    private static String first(Bundle results) {
        if (results == null) return "";
        ArrayList<String> list = results.getStringArrayList(SpeechRecognizer.RESULTS_RECOGNITION);
        return list == null || list.isEmpty() || list.get(0) == null ? "" : list.get(0);
    }

    private static final class Bridge implements RecognitionListener {
        private final Listener listener;

        Bridge(Listener listener) { this.listener = listener; }

        @Override public void onReadyForSpeech(Bundle params) { listener.onReady(); }
        @Override public void onBeginningOfSpeech() { }
        @Override public void onRmsChanged(float rmsdB) { listener.onLevel(rmsdB); }
        @Override public void onBufferReceived(byte[] buffer) { }
        @Override public void onEndOfSpeech() { listener.onEnd(); }
        @Override public void onError(int error) { listener.onError(error); }
        @Override public void onResults(Bundle results) { listener.onResult(first(results)); }
        @Override public void onPartialResults(Bundle partialResults) { listener.onPartial(first(partialResults)); }
        @Override public void onEvent(int eventType, Bundle params) { }
    }
}
