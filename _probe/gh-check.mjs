const TOKEN = process.env.GH_TOKEN;

if (!TOKEN) { console.error('缺少 GH_TOKEN'); process.exit(1); }

const H = {
  Authorization: `Bearer ${TOKEN}`,
  'Accept': 'application/vnd.github+json',
  'X-GitHub-Api-Version': '2022-11-28',
  'User-Agent': 'fanqiang123-upload',
};

async function api(path, opts = {}) {
  const r = await fetch('https://api.github.com' + path, {
    ...opts,
    headers: { ...H, ...(opts.headers || {}) },
  });
  const text = await r.text();
  let data;
  try { data = JSON.parse(text); } catch { data = text; }
  return { status: r.status, ok: r.ok, data };
}

(async () => {
  console.log('=== 1. 验证 token ===');
  const me = await api('/user');
  if (!me.ok) {
    console.log('  ✗ 失败:', me.status, typeof me.data === 'object' ? me.data.message : me.data);
    process.exit(1);
  }
  console.log(`  ✓ 账号: ${me.data.login}`);
  console.log(`  名称: ${me.data.name || '(未设置)'}`);
  console.log(`  公开仓库: ${me.data.public_repos}`);

  console.log('\n=== 2. 检查 token 权限范围 ===');
  const scopes = me.status === 200 ? 'ok' : '?';
  const r2 = await fetch('https://api.github.com/user', { headers: H });
  const scopeHeader = r2.headers.get('x-oauth-scopes');
  console.log('  scopes:', scopeHeader || '(fine-grained token，无此头)');

  console.log('\n=== 3. 目标仓库是否已存在 ===');
  const repoName = '翻墙123';
  const exist = await api(`/repos/${me.data.login}/${encodeURIComponent(repoName)}`);
  if (exist.ok) {
    console.log(`  已存在: ${exist.data.full_name}`);
    console.log(`  私有: ${exist.data.private}`);
  } else if (exist.status === 404) {
    console.log('  不存在，可以创建');
  } else {
    console.log('  查询异常:', exist.status, exist.data?.message);
  }
})();
