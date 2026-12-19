using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class WebGLGoogleIdTokenSourceTests
    {
        [Test]
        public void StartRequest_SynchronousPopupBlocked_ReturnsErrorWithoutNullRef()
        {
            var task = WebGLGoogleIdTokenSource.StartRequest(requestId =>
                WebGLGoogleIdTokenSource.CompleteRequest(requestId, WebGLGoogleIdTokenSource.StatusError, "popup_blocked"));

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(GoogleSignInStatus.Error, task.Result.Status);
            Assert.AreEqual("popup_blocked", task.Result.Error);
        }

        [Test]
        public void StartRequest_ReentryCancellingOldId_DoesNotClobberNewRequest()
        {
            var firstId = 0;
            var secondId = 0;

            var firstTask = WebGLGoogleIdTokenSource.StartRequest(id => firstId = id);
            var secondTask = WebGLGoogleIdTokenSource.StartRequest(id =>
            {
                secondId = id;
                WebGLGoogleIdTokenSource.CompleteRequest(firstId, WebGLGoogleIdTokenSource.StatusCancelled, string.Empty);
            });

            Assert.IsTrue(firstTask.IsCompletedSuccessfully);
            Assert.AreEqual(GoogleSignInStatus.Cancelled, firstTask.Result.Status);
            Assert.IsFalse(secondTask.IsCompleted);

            WebGLGoogleIdTokenSource.CompleteRequest(secondId, WebGLGoogleIdTokenSource.StatusSuccess, "id-tok-2");
            Assert.IsTrue(secondTask.IsCompletedSuccessfully);
            Assert.AreEqual(GoogleSignInStatus.Success, secondTask.Result.Status);
            Assert.AreEqual("id-tok-2", secondTask.Result.IdToken);
        }

        [Test]
        public void CompleteRequest_StaleRequestId_IsIgnored()
        {
            var activeId = 0;
            var task = WebGLGoogleIdTokenSource.StartRequest(id => activeId = id);

            WebGLGoogleIdTokenSource.CompleteRequest(activeId - 1, WebGLGoogleIdTokenSource.StatusError, "stale");
            Assert.IsFalse(task.IsCompleted);

            WebGLGoogleIdTokenSource.CompleteRequest(activeId, WebGLGoogleIdTokenSource.StatusSuccess, "fresh-tok");
            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("fresh-tok", task.Result.IdToken);
        }
    }
}
