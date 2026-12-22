# LxSourceDesk 推广站点

静态宣传页，结构参考 [lxmusic.app](https://lxmusic.app/)：首页、下载、使用指南、在线音源、常见问题、关于。

下载页提供：

- LxSourceDesk Windows 安装包
- LX Music 官方软件入口，与 [lxmusic.app/download](https://lxmusic.app/download) 一致：官方下载页、桌面端、Android 官方版、iOS 第三方入口

GEO / 生成式检索资料：

- `llms.txt`：产品事实与页面目录
- `llms-full.txt`：下载、步骤与常见问题全文
- 各页 JSON-LD、Open Graph、`robots.txt`、`sitemap.xml`

站点目前没有固定公网域名，`sitemap.xml` 使用相对路径。部署到正式域名后，把 sitemap 中的地址改成绝对 URL。

页面配色跟随系统浅色 / 深色模式自动切换，不需要手动选择主题。

本地预览：

```powershell
cd website
python -m http.server 8088
```

浏览器打开 http://127.0.0.1:8088/
