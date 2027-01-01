package com.pistachio.dissociation;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;

/**
 * 原生隐私门禁：在 Unity 引擎启动之前展示完整隐私政策。
 * 同意后才启动 UnityPlayerGameActivity，避免引擎在用户同意前读取传感器等信息。
 * 视觉为纯白底、黑白灰的极简排版。
 */
public class PrivacyGateActivity extends Activity {
    private static final String PREFS_NAME = "dissociation_privacy";
    private static final String KEY_AGREED = "agreed_v2";
    private static final String UNITY_ACTIVITY = "com.unity3d.player.UnityPlayerGameActivity";

    private static final int COLOR_BG = Color.parseColor("#FFFFFF");
    private static final int COLOR_INK = Color.parseColor("#111111");
    private static final int COLOR_BODY = Color.parseColor("#3C3C3C");
    private static final int COLOR_MUTED = Color.parseColor("#8C8C8C");
    private static final int COLOR_FAINT = Color.parseColor("#B7B7B7");
    private static final int COLOR_LINE = Color.parseColor("#ECECEC");

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        getWindow().setStatusBarColor(COLOR_BG);
        getWindow().setNavigationBarColor(COLOR_BG);
        getWindow().getDecorView().setSystemUiVisibility(
                View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR | View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);

        SharedPreferences prefs = getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        if (prefs.getBoolean(KEY_AGREED, false)) {
            launchUnity();
            return;
        }

        setContentView(buildContentView());
    }

    private View buildContentView() {
        final LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(COLOR_BG);
        final int padHorizontal = dp(24);
        final int padTop = dp(20);
        final int padBottom = dp(18);
        root.setPadding(padHorizontal, padTop, padHorizontal, padBottom);

        // targetSdk 35+ 强制 edge-to-edge，需要手动避让状态栏与导航栏。
        root.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
            @Override
            public WindowInsets onApplyWindowInsets(View view, WindowInsets insets) {
                view.setPadding(
                        padHorizontal + insets.getSystemWindowInsetLeft(),
                        padTop + insets.getSystemWindowInsetTop(),
                        padHorizontal + insets.getSystemWindowInsetRight(),
                        padBottom + insets.getSystemWindowInsetBottom());
                return insets;
            }
        });
        root.requestApplyInsets();

        TextView brand = new TextView(this);
        brand.setText("PISTACHIO STUDIO");
        brand.setTextColor(COLOR_FAINT);
        brand.setTextSize(TypedValue.COMPLEX_UNIT_SP, 10);
        brand.setLetterSpacing(0.30f);
        root.addView(brand);

        TextView title = new TextView(this);
        title.setText("隐私政策");
        title.setTextColor(COLOR_INK);
        title.setTextSize(TypedValue.COMPLEX_UNIT_SP, 30);
        title.setTypeface(Typeface.DEFAULT_BOLD);
        LinearLayout.LayoutParams titleParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        titleParams.topMargin = dp(14);
        root.addView(title, titleParams);

        TextView lead = new TextView(this);
        lead.setText("开始游戏前，请阅读并同意以下条款。同意后才会启动游戏引擎与 TapTap SDK。");
        lead.setTextColor(COLOR_MUTED);
        lead.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        lead.setLineSpacing(dp(3), 1f);
        LinearLayout.LayoutParams leadParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        leadParams.topMargin = dp(8);
        root.addView(lead, leadParams);

        root.addView(buildDivider(), dividerParams(dp(18), dp(18)));

        // 条款与按钮放在同一个滚动容器里：只有读到最底部才会看到确认按钮，
        // 不再常驻占据条款的可视高度。
        ScrollView scroll = new ScrollView(this);
        scroll.setVerticalScrollBarEnabled(false);
        scroll.setClipToPadding(false);
        LinearLayout.LayoutParams scrollParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f);
        root.addView(scroll, scrollParams);

        LinearLayout content = new LinearLayout(this);
        content.setOrientation(LinearLayout.VERTICAL);
        content.setPadding(0, 0, 0, dp(6));
        scroll.addView(content, new ScrollView.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        TextView body = new TextView(this);
        body.setText(loadPolicyText());
        body.setTextColor(COLOR_BODY);
        body.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        body.setLineSpacing(dp(5), 1f);
        content.addView(body, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        content.addView(buildDivider(), dividerParams(dp(14), dp(14)));

        Button agree = new Button(this);
        agree.setText("同意并继续");
        agree.setAllCaps(false);
        agree.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14);
        agree.setTextColor(Color.WHITE);
        agree.setTypeface(Typeface.DEFAULT_BOLD);
        agree.setStateListAnimator(null);
        agree.setMinHeight(0);
        agree.setMinimumHeight(0);
        agree.setPadding(dp(18), 0, dp(18), 0);
        GradientDrawable filled = new GradientDrawable();
        filled.setColor(COLOR_INK);
        filled.setCornerRadius(dp(22));
        agree.setBackground(filled);
        agree.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
                        .edit()
                        .putBoolean(KEY_AGREED, true)
                        .apply();
                launchUnity();
            }
        });
        LinearLayout.LayoutParams agreeParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(44));
        content.addView(agree, agreeParams);

        TextView disagree = new TextView(this);
        disagree.setText("不同意并退出");
        disagree.setTextColor(COLOR_FAINT);
        disagree.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
        disagree.setGravity(Gravity.CENTER);
        disagree.setPadding(0, dp(8), 0, dp(2));
        disagree.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                exitApp();
            }
        });
        LinearLayout.LayoutParams disagreeParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        disagreeParams.topMargin = dp(6);
        content.addView(disagree, disagreeParams);

        return root;
    }

    private View buildDivider() {
        View divider = new View(this);
        divider.setBackgroundColor(COLOR_LINE);
        return divider;
    }

    private LinearLayout.LayoutParams dividerParams(int topMargin, int bottomMargin) {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(1));
        params.topMargin = topMargin;
        params.bottomMargin = bottomMargin;
        return params;
    }

    private String loadPolicyText() {
        InputStream input = null;
        try {
            input = getAssets().open("privacy_policy.txt");
            ByteArrayOutputStream output = new ByteArrayOutputStream();
            byte[] buffer = new byte[8192];
            int read;
            while ((read = input.read(buffer)) != -1) {
                output.write(buffer, 0, read);
            }
            String text = output.toString("UTF-8");
            if (text != null && text.trim().length() > 0) {
                return text;
            }
        } catch (Exception ignored) {
            // 资源缺失时回退到内置摘要。
        } finally {
            if (input != null) {
                try {
                    input.close();
                } catch (Exception ignored) {
                    // 忽略关闭异常。
                }
            }
        }

        return "开心果工作室游戏（com.pistachio.dissociation）\n\n"
                + "我们仅收集完成 TapTap 登录、实名认证与防沉迷所必需的信息：账号标识、设备型号与系统版本、"
                + "设备标识符（Android ID、OAID）、网络类型与 IP、应用版本与运行日志、实名校验结果。\n\n"
                + "本应用仅申请 INTERNET 与 ACCESS_NETWORK_STATE 权限，不申请存储、位置、相机、麦克风、"
                + "通讯录、电话状态等权限，无法读取 IMEI/IMSI。\n\n"
                + "第三方 SDK：TapSDK 4.11.3（易玩（上海）网络科技有限公司），用于账号登录、实名认证与防沉迷。\n\n"
                + "完整条款：https://privacy.xn--rhyr4ib67a.top/privacy.html";
    }

    private void launchUnity() {
        Intent intent = new Intent();
        intent.setClassName(this, UNITY_ACTIVITY);
        intent.addFlags(Intent.FLAG_ACTIVITY_NO_ANIMATION);
        startActivity(intent);
        finish();
    }

    private void exitApp() {
        finishAffinity();
    }

    @Override
    public void onBackPressed() {
        exitApp();
    }

    private int dp(int value) {
        return (int) TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, value,
                getResources().getDisplayMetrics());
    }
}
