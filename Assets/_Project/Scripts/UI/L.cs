using System.Collections.Generic;
using DharohAR.Content;
using DharohAR.Core;

namespace DharohAR.UI
{
    /// <summary>App UI strings in English and Hindi. Site content comes from the manifest instead.</summary>
    public static class L
    {
        static readonly Dictionary<string, LocalizedText> Strings = new Dictionary<string, LocalizedText>
        {
            ["app.title"] = T("DharohAR", "धरोहरAR"),
            ["app.tagline"] = T("Explore India's heritage in AR", "AR में भारत की धरोहर देखें"),
            ["common.back"] = T("Back", "वापस"),
            ["common.retry"] = T("Try again", "फिर से कोशिश करें"),
            ["common.loading"] = T("Loading…", "लोड हो रहा है…"),
            ["common.settings"] = T("Settings", "सेटिंग्स"),
            ["common.close"] = T("Close", "बंद करें"),
            ["catalog.title"] = T("Heritage sites", "धरोहर स्थल"),
            ["catalog.empty"] = T("No sites are available.", "कोई स्थल उपलब्ध नहीं है।"),
            ["catalog.error"] = T("Sites could not be loaded.", "स्थल लोड नहीं हो सके।"),
            ["site.remoteTour"] = T("Start AR tour", "AR टूर शुरू करें"),
            ["site.remoteTourHint"] = T("Place a model of the site on a table or the floor.", "स्थल का मॉडल मेज़ या फ़र्श पर रखें।"),
            ["site.pois"] = T("{0} places to explore", "देखने के लिए {0} जगहें"),
            ["site.eras"] = T("{0} time periods", "{0} समय काल"),
            ["settings.title"] = T("Settings", "सेटिंग्स"),
            ["settings.language"] = T("Language", "भाषा"),
            ["settings.lang.en"] = T("English", "English"),
            ["settings.lang.hi"] = T("हिन्दी", "हिन्दी"),
            ["ar.scan"] = T("Scan the floor", "फ़र्श को स्कैन करें"),
            ["ar.scanHint"] = T("Slowly move your phone over a floor or table.", "फ़ोन को धीरे-धीरे फ़र्श या मेज़ पर घुमाएँ।"),
            ["ar.tapToPlace"] = T("Tap to place the model", "मॉडल रखने के लिए टैप करें"),
            ["ar.gestures"] = T("Drag to move · twist to rotate · pinch to scale", "खींचकर हिलाएँ · घुमाकर मोड़ें · पिंच से छोटा-बड़ा करें"),
            ["ar.reset"] = T("Reset", "रीसेट"),
            ["ar.error"] = T("This site could not be opened.", "यह स्थल खोला नहीं जा सका।"),
            ["tour.next"] = T("Next", "आगे"),
            ["tour.prev"] = T("Previous", "पीछे"),
            ["tour.play"] = T("Listen", "सुनें"),
            ["tour.pause"] = T("Pause", "रोकें"),
            ["tour.resume"] = T("Resume", "जारी रखें"),
            ["tour.step"] = T("{0} of {1}", "{1} में से {0}"),
            ["tour.era"] = T("Time travel", "समय यात्रा"),
            ["tour.source"] = T("Source: {0}", "स्रोत: {0}"),
            ["guide.open"] = T("On-site guide", "ऑन-साइट गाइड"),
            ["guide.openHint"] = T("At the site? Get directions and stories as you walk.", "स्थल पर हैं? चलते-चलते रास्ता और कहानियाँ पाएँ।"),
            ["guide.offer"] = T("You're at {0}", "आप {0} पर हैं"),
            ["guide.offerOpen"] = T("Open guide", "गाइड खोलें"),
            ["guide.atSite"] = T("You're at {0}", "आप {0} पर हैं"),
            ["guide.awayFromSite"] = T("{0} from the site", "स्थल से {0} दूर"),
            ["guide.here"] = T("Here", "यहीं"),
            ["guide.heard"] = T("heard", "सुना"),
            ["guide.skip"] = T("Skip", "छोड़ें"),
            ["guide.nowPlaying"] = T("Now playing: {0}", "अभी चल रहा है: {0}"),
            ["guide.noLocation"] = T("Without location the guide can't tell where you are. You can still tap a place to hear it.",
                "लोकेशन के बिना गाइड आपकी जगह नहीं जान सकता। आप फिर भी किसी जगह पर टैप करके सुन सकते हैं।"),
            ["guide.status.stopped"] = T("Location is off.", "लोकेशन बंद है।"),
            ["guide.status.starting"] = T("Finding your location…", "आपकी लोकेशन ढूँढी जा रही है…"),
            ["guide.status.running"] = T("Finding your location…", "आपकी लोकेशन ढूँढी जा रही है…"),
            ["guide.status.timedout"] = T("Couldn't get a location fix. Try moving to open sky.", "लोकेशन नहीं मिली। खुले आसमान के नीचे जाकर देखें।"),
            ["guide.status.disabled"] = T("Location is turned off on this phone. Turn it on in quick settings.", "इस फ़ोन पर लोकेशन बंद है। क्विक सेटिंग्स में चालू करें।"),
            ["guide.status.denied"] = T("Location permission is off.", "लोकेशन की अनुमति बंद है।"),
            ["guide.status.failed"] = T("Location isn't available right now.", "अभी लोकेशन उपलब्ध नहीं है।"),
            ["passport.title"] = T("Heritage passport", "धरोहर पासपोर्ट"),
            ["passport.open"] = T("Passport", "पासपोर्ट"),
            ["passport.stamps"] = T("Stamps", "मुहरें"),
            ["passport.trails"] = T("Trails", "ट्रेल"),
            ["passport.badges"] = T("Badges", "बैज"),
            ["passport.quizzes"] = T("Best quiz scores", "सबसे अच्छे क्विज़ स्कोर"),
            ["passport.noStamps"] = T("Visit a site, or scan its gate QR code, to collect its stamp.", "मुहर पाने के लिए किसी स्थल पर जाएँ या उसके गेट का QR कोड स्कैन करें।"),
            ["passport.noTrails"] = T("No trails yet.", "अभी कोई ट्रेल नहीं।"),
            ["passport.noBadges"] = T("Finish a trail or visit sites to earn badges.", "बैज पाने के लिए कोई ट्रेल पूरा करें या स्थलों पर जाएँ।"),
            ["passport.noQuizzes"] = T("Try a quiz from the guide to see your score here.", "गाइड से क्विज़ खेलें, आपका स्कोर यहाँ दिखेगा।"),
            ["passport.trailProgress"] = T("{0} of {1} places", "{1} में से {0} जगहें"),
            ["passport.bestScore"] = T("Best: {0}%", "सबसे अच्छा: {0}%"),
            ["passport.stamped"] = T("{0} stamped!", "{0} की मुहर लगी!"),
            ["passport.byGeo"] = T("Visited on site", "स्थल पर जाकर"),
            ["passport.byQr"] = T("Gate QR code", "गेट QR कोड"),
            ["passport.privacy"] = T("Your passport stays on this phone. It holds no name, account or location history.",
                "आपका पासपोर्ट इसी फ़ोन पर रहता है। इसमें कोई नाम, खाता या लोकेशन इतिहास नहीं होता।"),
            ["badge.first_site"] = T("First stamp", "पहली मुहर"),
            ["badge.first_site.desc"] = T("Visited your first heritage site.", "आपने अपना पहला धरोहर स्थल देखा।"),
            ["badge.three_sites"] = T("Explorer of three", "तीन स्थलों के खोजी"),
            ["badge.three_sites.desc"] = T("Stamps from three sites.", "तीन स्थलों की मुहरें।"),
            ["badge.five_quizzes"] = T("Quiz champion", "क्विज़ चैंपियन"),
            ["badge.five_quizzes.desc"] = T("Passed five quizzes.", "पाँच क्विज़ पास किए।"),
            ["badge.explorer"] = T("Highlights explorer", "मुख्य आकर्षण खोजी"),
            ["badge.explorer.desc"] = T("Saw every place on the Highlights trail.", "मुख्य आकर्षण ट्रेल की हर जगह देखी।"),
            ["perm.allow"] = T("Allow", "अनुमति दें"),
            ["perm.notNow"] = T("Not now", "अभी नहीं"),
            ["perm.denied"] = T("Permission was not given. You can try again.", "अनुमति नहीं मिली। आप फिर से कोशिश कर सकते हैं।"),
            ["perm.blocked"] = T("Permission is turned off. Turn it on in the phone's Settings → Apps → DharohAR → Permissions.",
                "अनुमति बंद है। फ़ोन की सेटिंग्स → ऐप्स → DharohAR → अनुमतियाँ में इसे चालू करें।"),
            ["perm.location.title"] = T("Use your location?", "अपनी लोकेशन इस्तेमाल करें?"),
            ["perm.location.body"] = T(
                "DharohAR uses your location only while the on-site guide is open, to show which places are near you and to play their story when you arrive. Your location isn't stored or tracked.",
                "धरोहरAR आपकी लोकेशन सिर्फ़ तब इस्तेमाल करता है जब ऑन-साइट गाइड खुला हो, ताकि पास की जगहें दिखा सके और वहाँ पहुँचने पर उनकी कहानी सुना सके। आपकी लोकेशन न सहेजी जाती है, न ट्रैक की जाती है।"),
        };

        static LocalizedText T(string en, string hi) => new LocalizedText { ["en"] = en, ["hi"] = hi };

        public static string Get(string key) =>
            Strings.TryGetValue(key, out var text) ? text.Get(AppState.Language) : key;

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        /// <summary>Site content in the current language (English fallback).</summary>
        public static string Of(LocalizedText text) => text == null ? string.Empty : text.Get(AppState.Language);
    }
}
