// Web build only (Unity includes .jslib files in web builds alone).
//
// 1. Pixel ratio (used by WebMobileTuning.cs): Unity's web player sizes the canvas with Module.devicePixelRatio
//    when it is set, else the screen's own ratio, so setting it here caps the render resolution whatever page
//    loads the build (Unity's index.html, a single-file build, an iframe).
//
// 2. Safari sound guard (installs itself at start-up, every browser): Unity decodes short sounds with
//    AudioContext.decodeAudioData. When Safari fails one ("EncodingError: Decoding failed", now and then on iPhones),
//    Unity handles it in its error callback, but the promise Safari also returns stays unhandled, and Unity's loader
//    turns any unhandled rejection into the "An error occurred running the Unity content" popup. Here every decode
//    gets a handler, and a failed decode is retried twice (150 / 300 ms later) before that one sound gives up.
//    Successful decodes behave exactly as before.
mergeInto(LibraryManager.library, {
  $SpotOnWebAudioGuard__postset: 'SpotOnWebAudioGuard();',
  $SpotOnWebAudioGuard: function () {
    var AC = window.AudioContext || window.webkitAudioContext;
    if (!AC || !AC.prototype.decodeAudioData || AC.prototype.decodeAudioData.spotOnGuard) return;
    var original = AC.prototype.decodeAudioData;

    function decodeOnce(ctx, data) {
      return new Promise(function (resolve, reject) {
        var p = original.call(ctx, data, resolve, reject);
        if (p && typeof p.then === 'function') p.then(null, function () {});   // the reject callback already has it
      });
    }

    var guarded = function (data, onSuccess, onError) {
      var ctx = this;
      var spare = null;
      try { spare = data.slice(0); } catch (e) {}   // decoding detaches the buffer: keep a copy for retries
      var tries = 0;
      function attempt(buffer) {
        return decodeOnce(ctx, buffer).then(null, function (err) {
          if (!spare || ++tries > 2) throw err;
          return new Promise(function (r) { setTimeout(r, 150 * tries); })
            .then(function () { return attempt(spare.slice(0)); });
        });
      }
      var result = attempt(data);
      result.then(
        function (audioBuffer) { if (onSuccess) onSuccess(audioBuffer); },
        function (err) {
          console.warn('Sound could not be decoded, it stays silent: ' + err);
          if (onError) onError(err);
        });
      return result;   // has a handler now, so it never reaches the loader's popup
    };
    guarded.spotOnGuard = true;
    AC.prototype.decodeAudioData = guarded;
  },

  // The ratio the canvas renders at now: the page's own setting (config.devicePixelRatio) if it set one, else the screen's.
  SpotOnWeb_GetDevicePixelRatio__deps: ['$SpotOnWebAudioGuard'],
  SpotOnWeb_GetDevicePixelRatio: function () {
    return Module.devicePixelRatio || window.devicePixelRatio || 1;
  },
  SpotOnWeb_SetDevicePixelRatio: function (ratio) {
    Module.devicePixelRatio = ratio;
  }
});
