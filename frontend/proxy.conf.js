// Proxies /api/* to the backend. The frontend is run separately from Aspire (`npm start`), so
// the normal target is the fallback below — it must match the API's launchSettings.json ports
// (http 5082 / https 7158), which Aspire binds when you run `dotnet run --project apphost`.
// The services__api__* env lookups remain only as a fallback for re-adding the frontend to Aspire.
const target =
  process.env['services__api__https__0'] ??
  process.env['services__api__http__0'] ??
  'https://localhost:7158';

module.exports = {
  '/api': {
    target,
    secure: false,
    changeOrigin: true,
    pathRewrite: { '^/api': '' },
  },
};
