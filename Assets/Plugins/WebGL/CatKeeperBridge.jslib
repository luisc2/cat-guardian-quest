mergeInto(LibraryManager.library, {
  // resonance é ignorado: o servidor calcula a recompensa.
  CK_SubmitRun: function (wave, score, sectorPtr, resonance) {
    window.parent.postMessage({
      type: "catkeeper_run",
      wave: wave,
      score: score,
      sector: UTF8ToString(sectorPtr)
    }, window.location.origin);
  }
});
