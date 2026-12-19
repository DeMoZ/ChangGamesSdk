var KcGoogleSignInLib = {
  $KcGoogleSignIn: {
    channelName: 'kruchaang-games-google-signin',
    pending: null,

    randomString: function () {
      var bytes = new Uint8Array(16);
      crypto.getRandomValues(bytes);
      return Array.prototype.map.call(bytes, function (b) { return ('0' + b.toString(16)).slice(-2); }).join('');
    },

    redirectUri: function () {
      return location.origin + location.pathname.replace(/[^\/]*$/, '') + 'google-auth/';
    },
  },

  KcGoogle_Start__deps: ['$KcGoogleSignIn'],
  KcGoogle_Start: function (requestId, clientIdPtr, callback) {
    var STATUS_SUCCESS = 0, STATUS_CANCELED = 1, STATUS_ERROR = 2;
    var lib = KcGoogleSignIn;
    var clientId = UTF8ToString(clientIdPtr);

    if (lib.pending) {
      lib.pending.finish(STATUS_CANCELED, '');
    }

    var state = lib.randomString();
    var pending = { done: false };
    var channel = null;
    var cancelTimer = 0;
    var timeoutTimer = 0;

    function cleanup() {
      window.removeEventListener('message', onWindowMessage);
      window.removeEventListener('focus', onFocus);
      document.removeEventListener('visibilitychange', onVisibilityChange);
      clearTimeout(cancelTimer);
      clearTimeout(timeoutTimer);
      if (channel) {
        channel.close();
      }
    }

    pending.finish = function (status, value) {
      if (pending.done) {
        return;
      }

      pending.done = true;
      if (lib.pending === pending) {
        lib.pending = null;
      }

      cleanup();
      var buffer = stringToNewUTF8(value || '');
      {{{ makeDynCall('viii', 'callback') }}}(requestId, status, buffer);
      _free(buffer);
    };

    function onResult(data) {
      if (!data || data.source !== lib.channelName || data.state !== state) {
        return;
      }

      if (data.idToken) {
        pending.finish(STATUS_SUCCESS, data.idToken);
      } else if (data.error === 'access_denied' || data.error === 'user_cancelled') {
        pending.finish(STATUS_CANCELED, '');
      } else {
        pending.finish(STATUS_ERROR, data.error || 'no id_token in the answer');
      }
    }

    function onWindowMessage(e) {
      if (e.origin === location.origin) {
        onResult(e.data);
      }
    }

    function onFocus() {
      clearTimeout(cancelTimer);
      cancelTimer = setTimeout(function () { pending.finish(STATUS_CANCELED, ''); }, 1500);
    }

    function onVisibilityChange() {
      if (document.visibilityState === 'visible') {
        onFocus();
      }
    }

    var params = new URLSearchParams({
      client_id: clientId,
      redirect_uri: lib.redirectUri(),
      response_type: 'id_token',
      scope: 'openid email profile',
      nonce: lib.randomString(),
      state: state,
      prompt: 'select_account',
    });

    var width = 500, height = 640;
    var left = Math.max(0, (window.screenX || 0) + ((window.outerWidth || width) - width) / 2);
    var top = Math.max(0, (window.screenY || 0) + ((window.outerHeight || height) - height) / 2);
    var popup = window.open('https://accounts.google.com/o/oauth2/v2/auth?' + params.toString(), lib.channelName,
      'popup,width=' + width + ',height=' + height + ',left=' + Math.round(left) + ',top=' + Math.round(top));

    lib.pending = pending;
    if (!popup) {
      pending.finish(STATUS_ERROR, 'popup_blocked');
      return;
    }

    if (typeof BroadcastChannel !== 'undefined') {
      channel = new BroadcastChannel(lib.channelName);
      channel.onmessage = function (e) { onResult(e.data); };
    }

    window.addEventListener('message', onWindowMessage);
    setTimeout(function () {
      if (!pending.done) {
        window.addEventListener('focus', onFocus);
        document.addEventListener('visibilitychange', onVisibilityChange);
      }
    }, 500);
    timeoutTimer = setTimeout(function () { pending.finish(STATUS_CANCELED, ''); }, 10 * 60 * 1000);
  },
};

autoAddDeps(KcGoogleSignInLib, '$KcGoogleSignIn');
mergeInto(LibraryManager.library, KcGoogleSignInLib);
