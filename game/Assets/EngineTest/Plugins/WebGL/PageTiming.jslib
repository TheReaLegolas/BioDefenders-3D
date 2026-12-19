mergeInto(LibraryManager.library, {
  // Milliseconds since the page started opening. Used to show the load time in the web build.
  PC_GetPageTimeMs: function () {
    return performance.now();
  }
});
