mergeInto(LibraryManager.library, {
  CK_SubmitRun: function (wave, score, sectorPtr, resonance) {
    window.parent.postMessage({
      type: "catkeeper_run",
      wave: wave,
      score: score,
      sector: UTF8ToString(sectorPtr),
      resonance_earned: resonance
    }, "*");
  }
});
