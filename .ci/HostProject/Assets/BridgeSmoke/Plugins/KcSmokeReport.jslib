mergeInto(LibraryManager.library, {
  KcSmoke_Report: function (textPtr) {
    var text = UTF8ToString(textPtr);
    window.__kcSmoke = text;
    document.title = text;
  }
});
