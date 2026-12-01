const TOKEN = process.env.GH_TOKEN;
const OWNER = 'blackbatwarrior';
const REPO = process.env.REPO_NAME || '翻墙123';

if (!TOKEN) { console.error('缺少 GH_TOKEN'); process.exit(1); }

const H = {
  Authorization: `Bearer ${TOKEN}`,
  'Accept': 'application/vnd.github+json',
  'X-GitHub-Api-Version': '2022-11-28',
  'User-Agent': 'fanqiang123-upload',
  'Content-Type': 'application/json',
};

async function api(path, body) {
  const r = await fetch('https://api.github.com' + path, {
    method: body ? 'POST' : 'GET',
    headers: H,
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await r.text();
  let data;
  try { data = JSON.parse(text); } catch { data = text; }
  return { status: r.status, ok: r.ok, data };
}

(async () => {
  console.log(`=== 创建仓库 ${OWNER}/${REPO} ===`);

  const res = await api('/user/repos', {
    name: REPO,
    description: '翻墙123 官方 Windows 桌面客户端 — 把网站装进独立窗口，去掉地址栏与浏览器菜单。约 1 MB，无后台常驻。',
    homepage: 'https://xn--123-rw7eh25o.com/',
    private: false,
    has_issues: true,
    has_wiki: false,
    has_projects: false,
    has_discussions: false,
    auto_init: false,
  });

  if (!res.ok) {
    console.log(`  ✗ 创建失败: ${res.status}`);
    console.log('  错误:', JSON.stringify(res.data.errors || res.data.message, null, 2));
    process.exit(1);
  }

  console.log('  ✓ 创建成功');
  console.log(`    全名: ${res.data.full_name}`);
  console.log(`    地址: ${res.data.html_url}`);
  console.log(`    可见: ${res.data.private ? '私有' : '公开'}`);
  console.log(`    clone(HTTPS): ${res.data.clone_url}`);
  console.log(`    clone(SSH):   ${res.data.ssh_url}`);

  console.log('\n=== 参数 ===');
  console.log('REPO_FULL=' + res.data.full_name);
  console.log('REPO_URL=' + res.data.html_url);
  console.log('REPO_SSH=' + res.data.ssh_url);
  console.log('REPO_HTTPS=' + res.data.clone_url);
})();
