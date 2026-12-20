package br.com.eduarda.mascote;

import android.app.Activity;
import android.os.Bundle;
import android.view.View;
import android.webkit.*;
import com.google.mlkit.vision.codescanner.GmsBarcodeScanning;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.concurrent.*;
import java.util.regex.*;
import org.json.JSONObject;

public final class MainActivity extends Activity {
    private WebView view;
    private final ExecutorService worker=Executors.newSingleThreadExecutor();
    private static final Pattern PAIR=Pattern.compile("^http://([0-9]{1,3}(?:\\.[0-9]{1,3}){3}):([0-9]{1,5})/#key=([0-9a-f]{48})$");
    private static final String HOME="https://eduarda.invalid/";
    @Override public void onCreate(Bundle state){
        super.onCreate(state);
        view=new WebView(this);
        view.setBackgroundColor(0xfffff8f1);
        view.setOnApplyWindowInsetsListener((v,insets)->{
            v.setPadding(insets.getSystemWindowInsetLeft(),insets.getSystemWindowInsetTop(),
                insets.getSystemWindowInsetRight(),insets.getSystemWindowInsetBottom());return insets;
        });
        setContentView(view);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR);
        WebSettings setup=view.getSettings();
        setup.setAllowFileAccess(false);setup.setAllowContentAccess(false);
        setup.setJavaScriptEnabled(true);setup.setDomStorageEnabled(true);setup.setBlockNetworkLoads(true);
        setup.setJavaScriptCanOpenWindowsAutomatically(false);
        view.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest req){return true;}
            @Override public boolean shouldOverrideUrlLoading(WebView v,String url){return true;}
        });
        view.addJavascriptInterface(new LocalPanel(),"EduardaAndroid");
        try(InputStream in=getAssets().open("Painel.html")){
            view.loadDataWithBaseURL(HOME,read(in,160000),"text/html","UTF-8",null);
        }catch(Exception err){finish();}
    }
    private static String read(InputStream input,int max) throws IOException {
        ByteArrayOutputStream out=new ByteArrayOutputStream();
        byte[] b=new byte[8192];int n;
        while((n=input.read(b))!=-1){
            if(out.size()+n>max)throw new IOException();
            out.write(b,0,n);
        }
        return out.toString("UTF-8");
    }
    private void js(String expression){
        runOnUiThread(()->{if(!isDestroyed()&&!isFinishing())view.evaluateJavascript(expression,null);});
    }
    private static boolean valid(String pair) {
        Matcher m=PAIR.matcher(pair.trim());
        if(!m.matches())return false;
        int port=Integer.parseInt(m.group(2));
        if(port<1024||port>65535)return false;
        String[] parts=m.group(1).split("\\.");
        for(String s:parts)if(Integer.parseInt(s)>255||!Integer.toString(Integer.parseInt(s)).equals(s))return false;
        int first=Integer.parseInt(parts[0]), second=Integer.parseInt(parts[1]);
        return first==10 || first==192&&second==168 || first==172&&second>=16&&second<=31;
    }
    private void scanResult(String s){
        js("window.onScan("+JSONObject.quote(s!=null&&valid(s)?s:"")+")");
    }
    private final class LocalPanel {
        @JavascriptInterface public void scan(){
            runOnUiThread(()-> GmsBarcodeScanning.getClient(MainActivity.this).startScan()
                .addOnSuccessListener(barcode->scanResult(barcode.getRawValue()))
                .addOnFailureListener(error->scanResult(""))
                .addOnCanceledListener(()->scanResult("")));
        }
        @JavascriptInterface public void send(int id,String pair,String route,String json){
            worker.execute(()->request(id,pair.trim(),route,json));
        }
    }
    private void request(int id,String pair,String route,String json){
        HttpURLConnection conn=null;
        try{
            if(!valid(pair)||!route.matches("current|preview|dress|message")||json.length()>4000)throw new IOException();
            Matcher m=PAIR.matcher(pair); if(!m.matches())throw new IOException();
            JSONObject obj=new JSONObject(json);obj.put("key",m.group(3));
            byte[] data=obj.toString().getBytes(StandardCharsets.UTF_8);
            URL url=new URL("http",m.group(1),Integer.parseInt(m.group(2)),"/"+route);
            conn=(HttpURLConnection)url.openConnection(Proxy.NO_PROXY);
            conn.setConnectTimeout(3500);conn.setReadTimeout(6000);conn.setInstanceFollowRedirects(false);
            conn.setUseCaches(false);conn.setRequestMethod("POST");conn.setDoOutput(true);
            conn.setRequestProperty("Content-Type","application/json");
            conn.setFixedLengthStreamingMode(data.length);
            try(OutputStream out=conn.getOutputStream()){out.write(data);}
            int status=conn.getResponseCode();String response="{}";
            if(status==200){try(InputStream in=conn.getInputStream()){response=read(in,600000);}}
            js("window.reply("+id+","+status+","+JSONObject.quote(response)+")");
        }catch(Exception ex){js("window.reply("+id+",0,'{}')");}
        finally{if(conn!=null)conn.disconnect();}
    }
    @Override public void onDestroy(){
        worker.shutdownNow();view.removeJavascriptInterface("EduardaAndroid");view.destroy();super.onDestroy();
    }
}
