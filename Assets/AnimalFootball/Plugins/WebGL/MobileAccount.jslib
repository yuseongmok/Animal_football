mergeInto(LibraryManager.library, {
  AFAccountView: function(json) {
    if (!window.afAccountView) return 0;
    return window.afAccountView(JSON.parse(UTF8ToString(json)), function(receiver, payload) {
      SendMessage(receiver, 'SubmitMobileAccount', payload);
    }) ? 1 : 0;
  }
});
