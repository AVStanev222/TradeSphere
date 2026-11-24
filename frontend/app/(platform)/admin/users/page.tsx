"use client";
import { useState } from "react";
import { Pencil, Loader2 } from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "@/components/auth-provider";
import { api } from "@/lib/api";
import { useResource } from "@/lib/use-resource";
import type { User, Page } from "@/lib/types";
import { date } from "@/lib/utils";
import {
  PageHeading,
  Loading,
  ErrorState,
  Pagination,
} from "@/components/common";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogTitle,
  DialogDescription,
} from "@/components/ui/dialog";
export default function Users() {
  const { user } = useAuth(),
    [page, setPage] = useState(1),
    [editing, setEditing] = useState<User | null>(null),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  const users = useResource<Page<User>>(
    `/admin/users?page=${page}&pageSize=10`,
  );
  async function save(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!editing) return;
    const f = new FormData(e.currentTarget);
    setBusy(true);
    setError("");
    try {
      await api(`/admin/users/${editing.id}`, {
        method: "PUT",
        body: JSON.stringify({
          role: f.get("role"),
          isActive: f.get("isActive") === "true",
        }),
      });
      toast.success(
        "User access updated. Existing sessions have been revoked.",
      );
      setEditing(null);
      users.reload();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="Your community."
        description="Review accounts, manage access, and assign platform roles."
      />
      <section className="panel">
        {users.loading ? (
          <Loading />
        ) : users.error ? (
          <ErrorState message={users.error} retry={users.reload} />
        ) : (
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>User</th>
                  <th>Role</th>
                  <th>Status</th>
                  <th>Joined</th>
                  <th className="align-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {users.data?.items.map((u) => (
                  <tr key={u.id}>
                    <td>
                      <strong>{u.fullName}</strong>
                      <small className="block muted">{u.email}</small>
                    </td>
                    <td>
                      <span className="category-badge">{u.role}</span>
                    </td>
                    <td>
                      <span className={u.isActive ? "positive" : "muted"}>
                        {u.isActive ? "Active" : "Deactivated"}
                      </span>
                    </td>
                    <td className="muted">{date(u.createdAt)}</td>
                    <td className="align-right">
                      <Button
                        size="sm"
                        variant="secondary"
                        disabled={u.id === user?.id}
                        onClick={() => {
                          setEditing(u);
                          setError("");
                        }}
                      >
                        <Pencil size={14} />
                        {u.id === user?.id ? "Your account" : "Manage"}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {users.data && (
          <Pagination
            page={page}
            pageSize={10}
            totalPages={users.data.totalPages}
            totalCount={users.data.totalCount}
            onPage={setPage}
          />
        )}
      </section>
      <Dialog
        open={!!editing}
        onOpenChange={(open) => {
          if (!open && !busy) setEditing(null);
        }}
      >
        <DialogContent>
          <DialogTitle>Manage {editing?.fullName}</DialogTitle>
          <DialogDescription>
            Changing access immediately revokes this user’s sessions.
            Deactivation preserves their trading history.
          </DialogDescription>
          <form onSubmit={save}>
            <label>
              Platform role
              <select name="role" defaultValue={editing?.role}>
                <option>User</option>
                <option>Admin</option>
              </select>
            </label>
            <label>
              Account status
              <select name="isActive" defaultValue={String(editing?.isActive)}>
                <option value="true">Active</option>
                <option value="false">Deactivated</option>
              </select>
            </label>
            {error && (
              <p className="form-error" role="alert">
                {error}
              </p>
            )}
            <div className="dialog-actions">
              <Button
                type="button"
                variant="secondary"
                disabled={busy}
                onClick={() => setEditing(null)}
              >
                Cancel
              </Button>
              <Button disabled={busy}>
                {busy && <Loader2 size={16} className="spin" />}Confirm access
                changes
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
    </>
  );
}
