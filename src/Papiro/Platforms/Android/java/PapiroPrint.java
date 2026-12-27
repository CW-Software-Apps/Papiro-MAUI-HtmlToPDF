package android.print;

import android.os.CancellationSignal;
import android.os.ParcelFileDescriptor;
import android.webkit.ValueCallback;

/**
 * Drives a {@link PrintDocumentAdapter} straight into a file, without the system print dialog.
 *
 * It lives in android.print because the constructors of the two callbacks are hidden from the public SDK stubs.
 * They are plain public constructors at runtime, on the "unsupported" list, which stays open to every target SDK.
 */
public final class PapiroPrint {
    private PapiroPrint() {
    }

    /** Calls {@code done} once: with null when the file is written, or with the error message. */
    public static void write(final PrintDocumentAdapter adapter, PrintAttributes attributes,
            final ParcelFileDescriptor output, final CancellationSignal cancel, final ValueCallback<String> done) {
        adapter.onStart();
        adapter.onLayout(null, attributes, cancel, new PrintDocumentAdapter.LayoutResultCallback() {
            @Override
            public void onLayoutFinished(PrintDocumentInfo info, boolean changed) {
                adapter.onWrite(new PageRange[] {PageRange.ALL_PAGES}, output, cancel,
                        new PrintDocumentAdapter.WriteResultCallback() {
                            @Override
                            public void onWriteFinished(PageRange[] pages) {
                                finish(pages.length > 0 ? null : "No page was created.");
                            }

                            @Override
                            public void onWriteFailed(CharSequence error) {
                                finish(message(error));
                            }

                            @Override
                            public void onWriteCancelled() {
                                finish("Cancelled.");
                            }
                        });
            }

            @Override
            public void onLayoutFailed(CharSequence error) {
                finish(message(error));
            }

            @Override
            public void onLayoutCancelled() {
                finish("Cancelled.");
            }

            private void finish(String error) {
                adapter.onFinish();
                done.onReceiveValue(error);
            }
        }, null);
    }

    private static String message(CharSequence error) {
        return error != null ? error.toString() : "The WebView could not print the document.";
    }
}
