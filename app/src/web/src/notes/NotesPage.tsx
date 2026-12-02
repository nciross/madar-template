import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { request } from "../app/api";
import { getAccessToken } from "../app/auth";

type Note = { id: string; text: string; createdAt: string };

const notesKey = ["notes"];

export function NotesPage() {
  const [text, setText] = useState("");
  const queryClient = useQueryClient();
  const notes = useQuery({
    queryKey: notesKey,
    queryFn: () => request<Note[]>("/api/notes", getAccessToken),
  });
  const create = useMutation({
    mutationFn: (value: string) =>
      request<Note>("/api/notes", getAccessToken, { method: "POST", body: { text: value } }),
    onSuccess: () => {
      setText("");
      return queryClient.invalidateQueries({ queryKey: notesKey });
    },
  });

  function submit(event: FormEvent) {
    event.preventDefault();
    create.mutate(text);
  }

  return (
    <main className="page">
      <h1>Notes</h1>
      <form className="form" onSubmit={submit}>
        <label htmlFor="text">New note</label>
        <input
          id="text"
          value={text}
          maxLength={500}
          required
          onChange={(event) => setText(event.target.value)}
        />
        <button type="submit" className="button" disabled={create.isPending}>
          Add note
        </button>
        {create.isError && (
          <p className="error" role="alert">
            {create.error.message}
          </p>
        )}
      </form>
      {notes.isPending && <p>Loading notes…</p>}
      {notes.isError && (
        <p className="error" role="alert">
          {notes.error.message}
        </p>
      )}
      {notes.data?.length === 0 && <p>No notes yet. Add the first one above.</p>}
      <ul className="list">
        {notes.data?.map((note) => (
          <li key={note.id}>{note.text}</li>
        ))}
      </ul>
    </main>
  );
}
