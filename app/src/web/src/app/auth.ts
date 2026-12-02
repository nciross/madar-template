import {
  InteractionRequiredAuthError,
  type IPublicClientApplication,
  PublicClientApplication,
} from "@azure/msal-browser";

type ClientConfig = { tenantId: string; clientId: string; scope: string };

let msal: IPublicClientApplication;
let scopes: string[];

export async function createAuth(): Promise<IPublicClientApplication> {
  const response = await fetch("/api/config");
  if (!response.ok) {
    throw new Error(`Could not load the sign-in configuration (${response.status})`);
  }

  const config = (await response.json()) as ClientConfig;
  if (!config.tenantId || !config.clientId || !config.scope) {
    throw new Error("AzureAd:TenantId, AzureAd:ClientId and AzureAd:Scope are not configured");
  }

  scopes = [config.scope];
  msal = new PublicClientApplication({
    auth: {
      clientId: config.clientId,
      authority: `https://login.microsoftonline.com/${config.tenantId}`,
      redirectUri: window.location.origin,
    },
    cache: { cacheLocation: "sessionStorage" },
  });
  await msal.initialize();
  await msal.handleRedirectPromise();
  msal.setActiveAccount(msal.getActiveAccount() ?? msal.getAllAccounts()[0] ?? null);
  return msal;
}

export const signIn = () => msal.loginRedirect({ scopes });

export const signOut = () => msal.logoutRedirect();

export async function getAccessToken(): Promise<string> {
  try {
    return (await msal.acquireTokenSilent({ scopes })).accessToken;
  } catch (error) {
    if (error instanceof InteractionRequiredAuthError) {
      await signIn();
    }
    throw error;
  }
}
