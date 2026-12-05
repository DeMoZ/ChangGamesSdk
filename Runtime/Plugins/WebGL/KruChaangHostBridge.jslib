mergeInto(LibraryManager.library, {
  KcHost_Init: function (callback) {
    if (window.kcHost) {
      return window.kcHost.channel;
    }
    var state = { channel: 0 };
    window.kcHost = state;
    var deliver = function (data, origin, fromParent) {
      var dataPtr = stringToNewUTF8(data);
      var originPtr = stringToNewUTF8(origin || '');
      try {
        {{{ makeDynCall('viii', 'callback') }}}(dataPtr, originPtr, fromParent ? 1 : 0);
      } finally {
        _free(dataPtr);
        _free(originPtr);
      }
    };
    var toText = function (data) {
      if (typeof data === 'string') {
        return data;
      }
      try {
        var text = JSON.stringify(data);
        return typeof text === 'string' ? text : null;
      } catch (e) {
        return null;
      }
    };
    if (window.changHost) {
      state.channel = 2;
      window.changHost.onmessage = function (event) {
        var text = toText(event && event.data !== undefined ? event.data : event);
        if (text !== null) {
          deliver(text, '', true);
        }
      };
    } else if (window.parent !== window) {
      state.channel = 1;
      window.addEventListener('message', function (event) {
        var text = toText(event.data);
        if (text !== null) {
          deliver(text, event.origin, event.source === window.parent);
        }
      });
    }
    return state.channel;
  },

  KcHost_GetFragment: function () {
    return stringToNewUTF8(window.location.hash || '');
  },

  KcHost_ClearFragment: function () {
    try {
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    } catch (e) {
    }
  },

  KcHost_GetHostname: function () {
    return stringToNewUTF8(window.location.hostname || '');
  },

  KcHost_Send: function (jsonPtr, targetOriginPtr) {
    var json = UTF8ToString(jsonPtr);
    var state = window.kcHost;
    if (!state) {
      return;
    }
    if (state.channel === 2) {
      window.changHost.postMessage(json);
      return;
    }
    if (state.channel !== 1) {
      return;
    }
    var target = targetOriginPtr ? UTF8ToString(targetOriginPtr) : '';
    if (!target || target === '*') {
      return;
    }
    window.parent.postMessage(JSON.parse(json), target);
  },

  KcHost_Navigate: function (urlPtr) {
    window.location.assign(UTF8ToString(urlPtr));
  }
});
