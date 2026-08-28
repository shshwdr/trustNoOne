mergeInto(LibraryManager.library, {
  FmodWebDecode_Start: function (dataPtr, length) {
    var src = new Uint8Array(HEAPU8.buffer, dataPtr, length);
    var copy = new Uint8Array(src);
    Module._FmodWebDecodeState = { status: 0 };
    var done = false;

    function finish(ok, buf) {
      if (done)
        return;
      done = true;
      if (!ok || !buf) {
        Module._FmodWebDecodeState = { status: -1 };
        return;
      }
      var ch = buf.numberOfChannels;
      var frames = buf.length;
      var pcm = new Float32Array(frames * ch);
      for (var c = 0; c < ch; c++) {
        var channel = buf.getChannelData(c);
        for (var i = 0; i < frames; i++)
          pcm[i * ch + c] = channel[i];
      }
      Module._FmodWebDecodeState = {
        status: 1,
        rate: buf.sampleRate | 0,
        ch: ch,
        frames: frames,
        pcm: pcm
      };
    }

    try {
      var Offline = window.OfflineAudioContext || window.webkitOfflineAudioContext;
      var ctx = new Offline(1, 1, 22050);
      var promise = ctx.decodeAudioData(copy.buffer, function (buf) {
        finish(true, buf);
      }, function () {
        finish(false);
      });
      if (promise && typeof promise.then === "function") {
        promise.then(function (buf) {
          finish(true, buf);
        }).catch(function () {
          finish(false);
        });
      }
    } catch (e) {
      finish(false);
    }
  },

  FmodWebDecode_Status: function () {
    return (Module._FmodWebDecodeState && Module._FmodWebDecodeState.status) || 0;
  },

  FmodWebDecode_Rate: function () {
    return Module._FmodWebDecodeState ? Module._FmodWebDecodeState.rate : 0;
  },

  FmodWebDecode_Channels: function () {
    return Module._FmodWebDecodeState ? Module._FmodWebDecodeState.ch : 0;
  },

  FmodWebDecode_Frames: function () {
    return Module._FmodWebDecodeState ? Module._FmodWebDecodeState.frames : 0;
  },

  FmodWebDecode_CopyPcm: function (destPtr) {
    var state = Module._FmodWebDecodeState;
    if (!state || !state.pcm)
      return;
    var dest = new Float32Array(HEAPU8.buffer, destPtr, state.pcm.length);
    dest.set(state.pcm);
    Module._FmodWebDecodeState = null;
  }
});
