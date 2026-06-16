package com.zy.remote;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.content.pm.ActivityInfo;
import android.content.res.Configuration;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.RectF;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.text.InputType;
import android.util.Base64;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.inputmethod.InputMethodManager;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

import org.json.JSONException;
import org.json.JSONObject;

import java.io.BufferedInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.io.UnsupportedEncodingException;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.HttpURLConnection;
import java.net.InetAddress;
import java.net.Socket;
import java.net.SocketTimeoutException;
import java.net.URL;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.security.SecureRandom;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class MainActivity extends Activity {
    private static final String PREFS = "zy_remote";
    private static final String PREF_HOST = "host";
    private static final String PREF_PORT = "port";
    private static final int DISCOVERY_PORT = 5056;
    private static final String DISCOVERY_PROBE = "ZY_REMOTE_DISCOVER_V1";

    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private final ExecutorService executor = Executors.newCachedThreadPool();
    private final ExecutorService controlExecutor = Executors.newSingleThreadExecutor();

    private SharedPreferences preferences;
    private RemoteScreenView remoteView;
    private TextView statusView;
    private SimpleWebSocketClient controlSocket;
    private volatile boolean frameLoopRunning;
    private String baseHttpUrl;
    private String baseWsUrl;
    private String sessionToken;
    private long lastMoveSentAt;
    private boolean fillScreenMode;
    private volatile int streamGeneration;
    private int streamMaxWidth = 1920;
    private int streamQuality = 85;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        preferences = getSharedPreferences(PREFS, MODE_PRIVATE);
        showConnectionScreen();
    }

    @Override
    protected void onDestroy() {
        frameLoopRunning = false;
        if (controlSocket != null) {
            controlSocket.close();
        }
        executor.shutdownNow();
        controlExecutor.shutdownNow();
        super.onDestroy();
    }

    @Override
    public void onConfigurationChanged(Configuration newConfig) {
        super.onConfigurationChanged(newConfig);
        if (sessionToken != null && baseHttpUrl != null) {
            showRemoteScreen();
        }
    }

    private void showConnectionScreen() {
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(20), dp(24), dp(20), dp(20));
        root.setGravity(Gravity.CENTER_HORIZONTAL);
        root.setBackgroundColor(Color.rgb(245, 247, 251));

        ImageView logo = new ImageView(this);
        logo.setImageResource(getResources().getIdentifier("zy_logo", "drawable", getPackageName()));
        logo.setBackgroundColor(Color.WHITE);
        logo.setPadding(dp(12), dp(8), dp(12), dp(8));
        logo.setScaleType(ImageView.ScaleType.FIT_CENTER);
        LinearLayout.LayoutParams logoParams = new LinearLayout.LayoutParams(dp(280), dp(96));
        logoParams.setMargins(0, 0, 0, dp(18));
        root.addView(logo, logoParams);

        TextView title = new TextView(this);
        title.setText("ZY Remote");
        title.setTextSize(24);
        title.setTextColor(Color.rgb(30, 60, 114));
        title.setTypeface(null, android.graphics.Typeface.BOLD);
        title.setGravity(Gravity.CENTER);
        root.addView(title, new LinearLayout.LayoutParams(-1, -2));

        TextView subtitle = new TextView(this);
        subtitle.setText("扫描电脑，输入 PIN 后连接");
        subtitle.setTextSize(14);
        subtitle.setTextColor(Color.rgb(75, 85, 99));
        subtitle.setGravity(Gravity.CENTER);
        LinearLayout.LayoutParams subtitleParams = new LinearLayout.LayoutParams(-1, -2);
        subtitleParams.setMargins(0, dp(6), 0, dp(22));
        root.addView(subtitle, subtitleParams);

        EditText hostInput = createInput("电脑 IP，例如 192.168.1.8", preferences.getString(PREF_HOST, "192.168."));
        EditText portInput = createInput("端口", preferences.getString(PREF_PORT, "5055"));
        portInput.setInputType(InputType.TYPE_CLASS_NUMBER);
        EditText pinInput = createInput("PIN", "");
        pinInput.setInputType(InputType.TYPE_CLASS_NUMBER);

        root.addView(hostInput);
        root.addView(portInput);
        root.addView(pinInput);

        LinearLayout actionRow = new LinearLayout(this);
        actionRow.setOrientation(LinearLayout.HORIZONTAL);
        actionRow.setGravity(Gravity.CENTER);
        LinearLayout.LayoutParams actionParams = new LinearLayout.LayoutParams(-1, dp(48));
        actionParams.setMargins(0, dp(14), 0, dp(12));

        Button connectButton = new Button(this);
        connectButton.setText("连接");
        connectButton.setTextColor(Color.WHITE);
        connectButton.setBackgroundColor(Color.rgb(5, 96, 246));
        actionRow.addView(connectButton, new LinearLayout.LayoutParams(0, -1, 1));

        Button scanButton = new Button(this);
        scanButton.setText("扫描");
        scanButton.setTextColor(Color.rgb(5, 96, 246));
        scanButton.setBackgroundColor(Color.WHITE);
        LinearLayout.LayoutParams scanParams = new LinearLayout.LayoutParams(dp(108), -1);
        scanParams.setMargins(dp(8), 0, 0, 0);
        actionRow.addView(scanButton, scanParams);

        root.addView(actionRow, actionParams);

        statusView = new TextView(this);
        statusView.setTextColor(Color.rgb(75, 85, 99));
        statusView.setTextSize(14);
        statusView.setGravity(Gravity.CENTER);
        root.addView(statusView, new LinearLayout.LayoutParams(-1, -2));

        connectButton.setOnClickListener(view -> {
            hideKeyboard(pinInput);
            connectButton.setEnabled(false);
            statusView.setText("正在连接...");
            connect(
                    hostInput.getText().toString().trim(),
                    portInput.getText().toString().trim(),
                    pinInput.getText().toString().trim(),
                    connectButton
            );
        });
        scanButton.setOnClickListener(view -> discoverAgent(hostInput, portInput, scanButton));

        setContentView(root);
    }

    private EditText createInput(String hint, String text) {
        EditText input = new EditText(this);
        input.setHint(hint);
        input.setText(text);
        input.setSingleLine(true);
        input.setTextSize(16);
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, dp(50));
        params.setMargins(0, 0, 0, dp(10));
        input.setLayoutParams(params);
        return input;
    }

    private void discoverAgent(EditText hostInput, EditText portInput, Button scanButton) {
        scanButton.setEnabled(false);
        statusView.setText("正在扫描局域网...");

        executor.execute(() -> {
            DatagramSocket socket = null;
            try {
                socket = new DatagramSocket();
                socket.setBroadcast(true);
                socket.setSoTimeout(2800);

                byte[] probe = DISCOVERY_PROBE.getBytes(StandardCharsets.UTF_8);
                DatagramPacket packet = new DatagramPacket(
                        probe,
                        probe.length,
                        InetAddress.getByName("255.255.255.255"),
                        DISCOVERY_PORT
                );
                socket.send(packet);

                byte[] buffer = new byte[2048];
                DatagramPacket response = new DatagramPacket(buffer, buffer.length);
                socket.receive(response);

                String body = new String(response.getData(), 0, response.getLength(), StandardCharsets.UTF_8);
                JSONObject json = new JSONObject(body);
                if (!"zy_remote_agent".equals(json.optString("type"))) {
                    throw new IOException("Unknown discovery response");
                }

                String host = response.getAddress().getHostAddress();
                String port = String.valueOf(json.optInt("port", 5055));
                String name = json.optString("name", host);
                String version = json.optString("version", "");

                preferences.edit()
                        .putString(PREF_HOST, host)
                        .putString(PREF_PORT, port)
                        .apply();

                mainHandler.post(() -> {
                    hostInput.setText(host);
                    portInput.setText(port);
                    statusView.setText("发现终端：" + name + (version.isEmpty() ? "" : " v" + version));
                    scanButton.setEnabled(true);
                });
            } catch (SocketTimeoutException timeout) {
                mainHandler.post(() -> {
                    statusView.setText("未发现终端，请检查 Wi-Fi 和防火墙。");
                    scanButton.setEnabled(true);
                });
            } catch (Exception error) {
                mainHandler.post(() -> {
                    statusView.setText("扫描失败：" + error.getMessage());
                    scanButton.setEnabled(true);
                });
            } finally {
                if (socket != null) {
                    socket.close();
                }
            }
        });
    }

    private void connect(String host, String port, String pin, Button connectButton) {
        executor.execute(() -> {
            try {
                if (host.isEmpty() || port.isEmpty() || pin.isEmpty()) {
                    throw new IOException("IP、端口和 PIN 不能为空");
                }

                baseHttpUrl = "http://" + host + ":" + port;
                baseWsUrl = "ws://" + host + ":" + port;
                String authUrl = baseHttpUrl + "/api/auth?pin=" + encode(pin);
                String body = getText(authUrl);
                JSONObject json = new JSONObject(body);
                sessionToken = json.getString("token");

                preferences.edit()
                        .putString(PREF_HOST, host)
                        .putString(PREF_PORT, port)
                        .apply();

                mainHandler.post(() -> {
                    showRemoteScreen();
                    openControlSocket();
                    startMjpegLoop();
                });
            } catch (Exception error) {
                mainHandler.post(() -> {
                    statusView.setText(error.getMessage());
                    connectButton.setEnabled(true);
                });
            }
        });
    }

    private void showRemoteScreen() {
        boolean isLandscape = getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE;

        remoteView = new RemoteScreenView(this);
        remoteView.setInputListener(new RemoteScreenView.InputListener() {
            @Override
            public void onPointer(String action, float x, float y) {
                sendPointer(action, x, y, "left");
            }

            @Override
            public void onWheel(int deltaY) {
                sendWheel(deltaY);
            }
        });
        remoteView.setFillMode(fillScreenMode);

        Button fitButton = smallButton("适应");
        Button fillButton = smallButton("填充");
        Button smoothButton = smallButton("流畅");
        Button clearButton = smallButton("高清");
        Button landscapeButton = smallButton("横屏");
        Button portraitButton = smallButton("竖屏");

        LinearLayout controlPanel = new LinearLayout(this);
        controlPanel.setOrientation(LinearLayout.VERTICAL);
        controlPanel.setPadding(dp(8), dp(6), dp(8), dp(4));
        controlPanel.setBackgroundColor(Color.rgb(5, 15, 47));

        LinearLayout modeRow = controlRow();
        addControlButton(modeRow, fitButton);
        addControlButton(modeRow, fillButton);
        addControlButton(modeRow, smoothButton);
        addControlButton(modeRow, clearButton);
        if (isLandscape) {
            addControlButton(modeRow, landscapeButton);
            addControlButton(modeRow, portraitButton);
            controlPanel.addView(modeRow);
        } else {
            controlPanel.addView(modeRow);
            LinearLayout orientationRow = controlRow();
            addControlButton(orientationRow, landscapeButton);
            addControlButton(orientationRow, portraitButton);
            controlPanel.addView(orientationRow);
        }

        fitButton.setOnClickListener(view -> {
            fillScreenMode = false;
            remoteView.setFillMode(false);
            remoteView.setStatus("适应模式");
        });
        fillButton.setOnClickListener(view -> {
            fillScreenMode = true;
            remoteView.setFillMode(true);
            remoteView.setStatus("填充模式");
        });
        smoothButton.setOnClickListener(view -> {
            streamMaxWidth = 1280;
            streamQuality = 68;
            remoteView.setStatus("流畅画质");
            restartMjpegLoop();
        });
        clearButton.setOnClickListener(view -> {
            streamMaxWidth = 1920;
            streamQuality = 85;
            remoteView.setStatus("高清画质");
            restartMjpegLoop();
        });
        landscapeButton.setOnClickListener(view -> setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_LANDSCAPE));
        portraitButton.setOnClickListener(view -> setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT));

        LinearLayout toolbar = new LinearLayout(this);
        toolbar.setOrientation(LinearLayout.VERTICAL);
        toolbar.setGravity(Gravity.CENTER_VERTICAL);
        toolbar.setPadding(dp(8), dp(6), dp(8), dp(8));
        toolbar.setBackgroundColor(Color.rgb(1, 22, 74));

        EditText textInput = new EditText(this);
        textInput.setSingleLine(true);
        textInput.setHint("输入到电脑");
        textInput.setTextColor(Color.WHITE);
        textInput.setHintTextColor(Color.rgb(156, 163, 175));
        toolbar.addView(textInput, new LinearLayout.LayoutParams(-1, dp(44)));

        Button sendButton = smallButton("发送");
        Button enterButton = smallButton("回车");
        Button backButton = smallButton("删除");
        Button rightButton = smallButton("右键");

        LinearLayout actionRow = controlRow();
        addControlButton(actionRow, sendButton);
        addControlButton(actionRow, enterButton);
        addControlButton(actionRow, backButton);
        addControlButton(actionRow, rightButton);
        toolbar.addView(actionRow);

        sendButton.setOnClickListener(view -> {
            String value = textInput.getText().toString();
            if (!value.isEmpty()) {
                sendText(value);
                textInput.setText("");
            }
        });
        enterButton.setOnClickListener(view -> sendKey("ENTER"));
        backButton.setOnClickListener(view -> sendKey("BACKSPACE"));
        rightButton.setOnClickListener(view -> {
            float[] last = remoteView.getLastNormalizedPoint();
            sendPointer("click", last[0], last[1], "right");
        });

        if (isLandscape) {
            FrameLayout root = new FrameLayout(this);
            root.setBackgroundColor(Color.rgb(5, 15, 47));
            root.addView(remoteView, new FrameLayout.LayoutParams(-1, -1));

            LinearLayout overlayPanel = new LinearLayout(this);
            overlayPanel.setOrientation(LinearLayout.VERTICAL);
            overlayPanel.setBackgroundColor(Color.argb(238, 5, 15, 47));
            overlayPanel.addView(controlPanel, new LinearLayout.LayoutParams(-1, -2));
            overlayPanel.addView(toolbar, new LinearLayout.LayoutParams(-1, -2));
            overlayPanel.setVisibility(View.GONE);

            FrameLayout.LayoutParams overlayParams = new FrameLayout.LayoutParams(-1, -2, Gravity.BOTTOM);
            root.addView(overlayPanel, overlayParams);

            Button toolButton = smallButton("工具");
            toolButton.setTextSize(14);
            toolButton.setOnClickListener(view -> {
                boolean shouldShow = overlayPanel.getVisibility() != View.VISIBLE;
                overlayPanel.setVisibility(shouldShow ? View.VISIBLE : View.GONE);
                toolButton.setText(shouldShow ? "隐藏" : "工具");
                if (!shouldShow) {
                    hideKeyboard(textInput);
                }
            });

            FrameLayout.LayoutParams toolParams = new FrameLayout.LayoutParams(
                    dp(76),
                    dp(42),
                    Gravity.TOP | Gravity.END
            );
            toolParams.setMargins(0, dp(10), dp(10), 0);
            root.addView(toolButton, toolParams);

            setContentView(root);
            return;
        }

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(Color.rgb(5, 15, 47));
        root.addView(remoteView, new LinearLayout.LayoutParams(-1, 0, 1));
        root.addView(controlPanel, new LinearLayout.LayoutParams(-1, -2));
        root.addView(toolbar, new LinearLayout.LayoutParams(-1, -2));

        setContentView(root);
    }

    private Button smallButton(String label) {
        Button button = new Button(this);
        button.setText(label);
        button.setAllCaps(false);
        button.setTextSize(15);
        button.setMinWidth(0);
        button.setMinimumWidth(0);
        button.setMinHeight(0);
        button.setPadding(dp(2), 0, dp(2), 0);
        button.setTextColor(Color.WHITE);
        button.setBackgroundColor(Color.rgb(5, 96, 246));
        return button;
    }

    private LinearLayout controlRow() {
        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setPadding(0, dp(2), 0, dp(2));
        row.setBaselineAligned(false);
        return row;
    }

    private void addControlButton(LinearLayout row, Button button) {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(0, dp(44), 1);
        params.setMargins(dp(3), 0, dp(3), 0);
        row.addView(button, params);
    }

    private void openControlSocket() {
        controlSocket = new SimpleWebSocketClient(baseWsUrl + "/control?token=" + encode(sessionToken));
        executor.execute(() -> {
            try {
                controlSocket.connect();
                mainHandler.post(() -> remoteView.setStatus("控制通道已连接"));
            } catch (IOException error) {
                mainHandler.post(() -> remoteView.setStatus("控制通道使用 HTTP 备用模式"));
            }
        });
    }

    private void startMjpegLoop() {
        frameLoopRunning = true;
        int generation = ++streamGeneration;
        executor.execute(() -> {
            while (frameLoopRunning && generation == streamGeneration) {
                HttpURLConnection connection = null;
                try {
                    String url = baseHttpUrl
                            + "/stream?token=" + encode(sessionToken)
                            + "&maxWidth=" + streamMaxWidth
                            + "&quality=" + streamQuality;
                    connection = (HttpURLConnection) new URL(url).openConnection();
                    connection.setConnectTimeout(5000);
                    connection.setReadTimeout(0);
                    connection.setUseCaches(false);

                    int code = connection.getResponseCode();
                    if (code < 200 || code >= 300) {
                        throw new IOException("Stream HTTP " + code);
                    }

                    try (InputStream inputStream = new BufferedInputStream(connection.getInputStream(), 64 * 1024)) {
                        while (frameLoopRunning && generation == streamGeneration) {
                            byte[] jpeg = readNextJpeg(inputStream);
                            if (jpeg == null) {
                                break;
                            }

                            Bitmap bitmap = BitmapFactory.decodeByteArray(jpeg, 0, jpeg.length);
                            if (bitmap != null) {
                                mainHandler.post(() -> remoteView.setBitmap(bitmap));
                            }
                        }
                    }
                } catch (Exception error) {
                    mainHandler.post(() -> {
                        if (remoteView != null) {
                            remoteView.setStatus("等待画面流...");
                        }
                    });
                    sleep(500);
                } finally {
                    if (connection != null) {
                        connection.disconnect();
                    }
                }
            }
        });
    }

    private void restartMjpegLoop() {
        if (sessionToken == null || baseHttpUrl == null) {
            return;
        }

        streamGeneration++;
        frameLoopRunning = false;
        sleep(120);
        startMjpegLoop();
    }

    private void sendPointer(String action, float x, float y, String button) {
        if ("move".equals(action)) {
            long now = System.currentTimeMillis();
            if (now - lastMoveSentAt < 18) {
                return;
            }
            lastMoveSentAt = now;
        }

        try {
            JSONObject json = new JSONObject();
            json.put("type", "pointer");
            json.put("action", action);
            json.put("x", x);
            json.put("y", y);
            json.put("button", button);
            send(json);
        } catch (JSONException ignored) {
        }
    }

    private void sendWheel(int deltaY) {
        try {
            JSONObject json = new JSONObject();
            json.put("type", "wheel");
            json.put("deltaY", deltaY);
            send(json);
        } catch (JSONException ignored) {
        }
    }

    private void sendText(String value) {
        try {
            JSONObject json = new JSONObject();
            json.put("type", "text");
            json.put("value", value);
            send(json);
        } catch (JSONException ignored) {
        }
    }

    private void sendKey(String key) {
        try {
            JSONObject json = new JSONObject();
            json.put("type", "key");
            json.put("action", "press");
            json.put("key", key);
            send(json);
        } catch (JSONException ignored) {
        }
    }

    private void send(JSONObject json) {
        String payload = json.toString();
        controlExecutor.execute(() -> {
            try {
                if (controlSocket != null && controlSocket.sendText(payload)) {
                    return;
                }
                postJson(baseHttpUrl + "/api/control?token=" + encode(sessionToken), payload);
            } catch (IOException ignored) {
            }
        });
    }

    private static String encode(String value) {
        try {
            return URLEncoder.encode(value, "UTF-8");
        } catch (UnsupportedEncodingException error) {
            throw new IllegalStateException(error);
        }
    }

    private static String getText(String url) throws IOException {
        byte[] bytes = getBytes(url);
        return new String(bytes, StandardCharsets.UTF_8);
    }

    private static byte[] getBytes(String url) throws IOException {
        HttpURLConnection connection = (HttpURLConnection) new URL(url).openConnection();
        connection.setConnectTimeout(5000);
        connection.setReadTimeout(10000);
        connection.setUseCaches(false);

        int code = connection.getResponseCode();
        if (code < 200 || code >= 300) {
            throw new IOException("HTTP " + code);
        }

        try (InputStream inputStream = connection.getInputStream();
             ByteArrayOutputStream outputStream = new ByteArrayOutputStream()) {
            byte[] buffer = new byte[16 * 1024];
            int read;
            while ((read = inputStream.read(buffer)) != -1) {
                outputStream.write(buffer, 0, read);
            }
            return outputStream.toByteArray();
        } finally {
            connection.disconnect();
        }
    }

    private static void postJson(String url, String payload) throws IOException {
        byte[] body = payload.getBytes(StandardCharsets.UTF_8);
        HttpURLConnection connection = (HttpURLConnection) new URL(url).openConnection();
        connection.setConnectTimeout(3000);
        connection.setReadTimeout(3000);
        connection.setRequestMethod("POST");
        connection.setRequestProperty("Content-Type", "application/json; charset=utf-8");
        connection.setDoOutput(true);

        try (OutputStream outputStream = connection.getOutputStream()) {
            outputStream.write(body);
        }

        int code = connection.getResponseCode();
        connection.disconnect();

        if (code < 200 || code >= 300) {
            throw new IOException("HTTP " + code);
        }
    }

    private static byte[] readNextJpeg(InputStream inputStream) throws IOException {
        ByteArrayOutputStream jpeg = null;
        int previous = -1;
        int current;

        while ((current = inputStream.read()) != -1) {
            if (jpeg == null) {
                if (previous == 0xFF && current == 0xD8) {
                    jpeg = new ByteArrayOutputStream(64 * 1024);
                    jpeg.write(0xFF);
                    jpeg.write(0xD8);
                }
            } else {
                jpeg.write(current);
                if (previous == 0xFF && current == 0xD9) {
                    return jpeg.toByteArray();
                }
            }

            previous = current;
        }

        return null;
    }

    private static void sleep(long millis) {
        try {
            Thread.sleep(millis);
        } catch (InterruptedException interrupted) {
            Thread.currentThread().interrupt();
        }
    }

    private void hideKeyboard(View view) {
        InputMethodManager manager = (InputMethodManager) getSystemService(Context.INPUT_METHOD_SERVICE);
        if (manager != null) {
            manager.hideSoftInputFromWindow(view.getWindowToken(), 0);
        }
    }

    private int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }

    public static final class RemoteScreenView extends View {
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
        private final RectF target = new RectF();
        private Bitmap bitmap;
        private InputListener inputListener;
        private String status = "等待画面...";
        private float lastX = 0.5f;
        private float lastY = 0.5f;
        private float previousTwoFingerY = 0f;
        private boolean fillMode;

        public RemoteScreenView(Context context) {
            super(context);
            setFocusable(true);
        }

        public void setInputListener(InputListener inputListener) {
            this.inputListener = inputListener;
        }

        public void setBitmap(Bitmap bitmap) {
            Bitmap old = this.bitmap;
            this.bitmap = bitmap;
            status = "";
            invalidate();
            if (old != null && old != bitmap && !old.isRecycled()) {
                old.recycle();
            }
        }

        public void setStatus(String status) {
            this.status = status == null ? "" : status;
            invalidate();
        }

        public void setFillMode(boolean fillMode) {
            this.fillMode = fillMode;
            invalidate();
        }

        public float[] getLastNormalizedPoint() {
            return new float[]{lastX, lastY};
        }

        @Override
        protected void onDraw(Canvas canvas) {
            canvas.drawColor(Color.rgb(5, 15, 47));

            if (bitmap == null) {
                paint.setColor(Color.rgb(209, 213, 219));
                paint.setTextSize(38f);
                paint.setTextAlign(Paint.Align.CENTER);
                canvas.drawText(status, getWidth() / 2f, getHeight() / 2f, paint);
                return;
            }

            computeTargetRect();
            canvas.drawBitmap(bitmap, null, target, paint);

            if (!status.isEmpty()) {
                paint.setColor(Color.argb(190, 17, 24, 39));
                canvas.drawRect(0, 0, getWidth(), 54, paint);
                paint.setColor(Color.WHITE);
                paint.setTextSize(28f);
                paint.setTextAlign(Paint.Align.LEFT);
                canvas.drawText(status, 18, 36, paint);
            }
        }

        @Override
        public boolean onTouchEvent(MotionEvent event) {
            if (bitmap == null || inputListener == null) {
                return true;
            }

            if (event.getPointerCount() == 2) {
                handleTwoFingerScroll(event);
                return true;
            }

            float[] point = toNormalized(event.getX(), event.getY());
            if (point == null) {
                return true;
            }

            lastX = point[0];
            lastY = point[1];

            switch (event.getActionMasked()) {
                case MotionEvent.ACTION_DOWN:
                    inputListener.onPointer("down", lastX, lastY);
                    return true;
                case MotionEvent.ACTION_MOVE:
                    inputListener.onPointer("move", lastX, lastY);
                    return true;
                case MotionEvent.ACTION_UP:
                case MotionEvent.ACTION_CANCEL:
                    inputListener.onPointer("up", lastX, lastY);
                    return true;
                default:
                    return true;
            }
        }

        private void handleTwoFingerScroll(MotionEvent event) {
            float averageY = (event.getY(0) + event.getY(1)) / 2f;

            if (event.getActionMasked() == MotionEvent.ACTION_POINTER_DOWN) {
                previousTwoFingerY = averageY;
                return;
            }

            if (event.getActionMasked() == MotionEvent.ACTION_MOVE && previousTwoFingerY > 0) {
                float delta = previousTwoFingerY - averageY;
                if (Math.abs(delta) > 10f) {
                    inputListener.onWheel(delta > 0 ? 120 : -120);
                    previousTwoFingerY = averageY;
                }
            }

            if (event.getActionMasked() == MotionEvent.ACTION_POINTER_UP) {
                previousTwoFingerY = 0;
            }
        }

        private float[] toNormalized(float x, float y) {
            computeTargetRect();
            if (!target.contains(x, y)) {
                return null;
            }

            return new float[]{
                    clamp((x - target.left) / target.width()),
                    clamp((y - target.top) / target.height())
            };
        }

        private void computeTargetRect() {
            if (bitmap == null) {
                target.set(0, 0, getWidth(), getHeight());
                return;
            }

            float viewRatio = getWidth() / (float) Math.max(1, getHeight());
            float imageRatio = bitmap.getWidth() / (float) Math.max(1, bitmap.getHeight());

            boolean matchWidth = fillMode ? imageRatio < viewRatio : imageRatio > viewRatio;

            if (matchWidth) {
                float width = getWidth();
                float height = width / imageRatio;
                float top = (getHeight() - height) / 2f;
                target.set(0, top, width, top + height);
            } else {
                float height = getHeight();
                float width = height * imageRatio;
                float left = (getWidth() - width) / 2f;
                target.set(left, 0, left + width, height);
            }
        }

        private static float clamp(float value) {
            return Math.max(0f, Math.min(1f, value));
        }

        public interface InputListener {
            void onPointer(String action, float x, float y);

            void onWheel(int deltaY);
        }
    }

    private static final class SimpleWebSocketClient {
        private final String url;
        private final SecureRandom random = new SecureRandom();
        private Socket socket;
        private OutputStream outputStream;
        private volatile boolean connected;

        SimpleWebSocketClient(String url) {
            this.url = url;
        }

        void connect() throws IOException {
            URL parsed = new URL(url);
            int port = parsed.getPort() == -1 ? 80 : parsed.getPort();
            String path = parsed.getFile().isEmpty() ? "/" : parsed.getFile();

            socket = new Socket(parsed.getHost(), port);
            socket.setTcpNoDelay(true);
            outputStream = socket.getOutputStream();

            byte[] nonce = new byte[16];
            random.nextBytes(nonce);
            String key = Base64.encodeToString(nonce, Base64.NO_WRAP);
            String request = "GET " + path + " HTTP/1.1\r\n"
                    + "Host: " + parsed.getHost() + ":" + port + "\r\n"
                    + "Upgrade: websocket\r\n"
                    + "Connection: Upgrade\r\n"
                    + "Sec-WebSocket-Key: " + key + "\r\n"
                    + "Sec-WebSocket-Version: 13\r\n"
                    + "\r\n";

            outputStream.write(request.getBytes(StandardCharsets.US_ASCII));
            outputStream.flush();

            String response = readHttpHeader(socket.getInputStream());
            if (!response.startsWith("HTTP/1.1 101") && !response.startsWith("HTTP/1.0 101")) {
                close();
                throw new IOException("WebSocket handshake failed");
            }

            connected = true;
        }

        synchronized boolean sendText(String text) {
            if (!connected || outputStream == null) {
                return false;
            }

            try {
                byte[] payload = text.getBytes(StandardCharsets.UTF_8);
                outputStream.write(0x81);

                if (payload.length <= 125) {
                    outputStream.write(0x80 | payload.length);
                } else if (payload.length <= 65535) {
                    outputStream.write(0x80 | 126);
                    outputStream.write((payload.length >> 8) & 0xFF);
                    outputStream.write(payload.length & 0xFF);
                } else {
                    return false;
                }

                byte[] mask = new byte[4];
                random.nextBytes(mask);
                outputStream.write(mask);

                for (int i = 0; i < payload.length; i++) {
                    outputStream.write(payload[i] ^ mask[i % 4]);
                }

                outputStream.flush();
                return true;
            } catch (IOException error) {
                close();
                return false;
            }
        }

        synchronized void close() {
            connected = false;
            if (socket != null) {
                try {
                    socket.close();
                } catch (IOException ignored) {
                }
            }
            socket = null;
            outputStream = null;
        }

        private static String readHttpHeader(InputStream inputStream) throws IOException {
            ByteArrayOutputStream buffer = new ByteArrayOutputStream(1024);
            int previous3 = -1;
            int previous2 = -1;
            int previous1 = -1;
            int current;

            while ((current = inputStream.read()) != -1) {
                buffer.write(current);
                if (previous3 == '\r' && previous2 == '\n' && previous1 == '\r' && current == '\n') {
                    break;
                }
                previous3 = previous2;
                previous2 = previous1;
                previous1 = current;
            }

            return buffer.toString("US-ASCII");
        }
    }
}
