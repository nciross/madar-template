import { AuthenticatedTemplate, UnauthenticatedTemplate } from "@azure/msal-react";
import { NotesPage } from "../notes/NotesPage";
import { signIn, signOut } from "./auth";

export function App() {
  return (
    <>
      <AuthenticatedTemplate>
        <header className="bar">
          <strong>MadarApp</strong>
          <button type="button" className="button-quiet" onClick={signOut}>
            Sign out
          </button>
        </header>
        <NotesPage />
      </AuthenticatedTemplate>
      <UnauthenticatedTemplate>
        <main className="page">
          <h1>MadarApp</h1>
          <p>Sign in with your company account to continue.</p>
          <button type="button" className="button" onClick={signIn}>
            Sign in
          </button>
        </main>
      </UnauthenticatedTemplate>
    </>
  );
}
