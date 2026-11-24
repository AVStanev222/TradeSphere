"use client";
import { useState } from "react";
import { Plus, Pencil, Trash2, Loader2 } from "lucide-react";
import { toast } from "sonner";
import { api, params } from "@/lib/api";
import { useResource } from "@/lib/use-resource";
import type { Asset, Category, Page } from "@/lib/types";
import { money } from "@/lib/utils";
import {
  AssetIcon,
  PageHeading,
  ErrorState,
  Loading,
  Empty,
  Pagination,
} from "./common";
import { Button } from "./ui/button";
import {
  Dialog,
  DialogContent,
  DialogTitle,
  DialogDescription,
} from "./ui/dialog";
function isAssetRecord(value: Category): value is Asset {
  return "symbol" in value;
}
export function AdminManager({ kind }: { kind: "assets" | "categories" }) {
  const isAsset = kind === "assets",
    [page, setPage] = useState(1),
    [editing, setEditing] = useState<Asset | Category | "new" | null>(null),
    [deleting, setDeleting] = useState<Asset | Category | null>(null),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  const assets = useResource<Page<Asset>>(
      isAsset ? `/assets?${params({ page, pageSize: 10 })}` : null,
    ),
    categories = useResource<Category[]>("/categories");
  const data = isAsset ? assets.data?.items : categories.data,
    resource = isAsset ? assets : categories;
  const item = editing && editing !== "new" ? editing : null;
  const close = () => {
    setEditing(null);
    setError("");
  };
  async function save(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setBusy(true);
    setError("");
    const f = new FormData(e.currentTarget);
    const body = {
      name: f.get("name"),
      description: f.get("description"),
      ...(isAsset
        ? {
            symbol: f.get("symbol"),
            currentPrice: f.get("currentPrice"),
            categoryId: Number(f.get("categoryId")),
          }
        : {}),
    };
    try {
      await api(`/${kind}${item ? `/${item.id}` : ""}`, {
        method: item ? "PUT" : "POST",
        body: JSON.stringify(body),
      });
      toast.success(`${isAsset ? "Asset" : "Category"} saved.`);
      close();
      resource.reload();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  async function remove() {
    if (!deleting) return;
    setBusy(true);
    setError("");
    try {
      await api(`/${kind}/${deleting.id}`, { method: "DELETE", body: "{}" });
      toast.success("Deleted successfully.");
      setDeleting(null);
      resource.reload();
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
        title={isAsset ? "Manage assets." : "Market categories."}
        description={
          isAsset
            ? "Manage assets and reference prices. Live feeds update connected assets automatically."
            : "Keep your marketplace organized and easy to explore."
        }
        action={
          <Button
            onClick={() => {
              setEditing("new");
              setError("");
            }}
          >
            <Plus size={17} />
            Add {isAsset ? "asset" : "category"}
          </Button>
        }
      />
      <section className="panel">
        {resource.error ? (
          <ErrorState message={resource.error} retry={resource.reload} />
        ) : resource.loading ? (
          <Loading />
        ) : !data?.length ? (
          <Empty
            title="Ready for something new"
            description={`Add your first ${isAsset ? "asset" : "category"} to get started.`}
          />
        ) : (
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>{isAsset ? "Asset" : "Category"}</th>
                  {isAsset ? (
                    <>
                      <th>Category</th>
                      <th>Price</th>
                    </>
                  ) : (
                    <th>Description</th>
                  )}
                  <th className="align-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.map((x) => (
                  <tr key={x.id}>
                    <td>
                      {isAssetRecord(x) ? (
                        <div className="asset-cell">
                          <AssetIcon symbol={x.symbol} />
                          <span>
                            <strong>{x.name}</strong>
                            <small>{x.symbol}</small>
                          </span>
                        </div>
                      ) : (
                        <strong>{x.name}</strong>
                      )}
                    </td>
                    {isAssetRecord(x) ? (
                      <>
                        <td>
                          <span className="category-badge">{x.category}</span>
                        </td>
                        <td className="numeric">{money(x.currentPrice, 4)}</td>
                      </>
                    ) : (
                      <td className="muted description-cell">
                        {x.description}
                      </td>
                    )}
                    <td>
                      <div className="row-actions">
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Edit ${x.name}`}
                          onClick={() => {
                            setEditing(x);
                            setError("");
                          }}
                        >
                          <Pencil size={16} />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Delete ${x.name}`}
                          onClick={() => {
                            setDeleting(x);
                            setError("");
                          }}
                        >
                          <Trash2 size={16} />
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {isAsset && assets.data && (
          <Pagination
            page={page}
            pageSize={10}
            totalPages={assets.data.totalPages}
            totalCount={assets.data.totalCount}
            onPage={setPage}
          />
        )}
      </section>
      <Dialog
        open={editing !== null}
        onOpenChange={(open) => {
          if (!open && !busy) close();
        }}
      >
        <DialogContent>
          <DialogTitle>
            {item ? "Edit" : "Add"} {isAsset ? "asset" : "category"}
          </DialogTitle>
          <DialogDescription>
            {isAsset
              ? "Reference prices apply to manual trading. Connected assets use provider quotes, which override this reference price."
              : "Give this group a clear name and description."}
          </DialogDescription>
          <form onSubmit={save}>
            <label>
              Name
              <input
                name="name"
                defaultValue={item?.name || ""}
                required
                minLength={2}
                maxLength={isAsset ? 100 : 50}
              />
            </label>
            {isAsset && (
              <div className="form-row">
                <label>
                  Symbol
                  <input
                    name="symbol"
                    defaultValue={
                      item && isAssetRecord(item) ? item.symbol : ""
                    }
                    required
                    pattern="[A-Z0-9.\-]{1,12}"
                    maxLength={12}
                    placeholder="AAPL"
                  />
                </label>
                <label>
                  Price (virtual USD)
                  <input
                    name="currentPrice"
                    type="number"
                    step="0.0001"
                    min="0.0001"
                    max="1000000000"
                    defaultValue={
                      item && isAssetRecord(item) ? item.currentPrice : ""
                    }
                    required
                  />
                </label>
              </div>
            )}
            <label>
              Description
              <textarea
                name="description"
                defaultValue={item?.description || ""}
                required
                maxLength={isAsset ? 2000 : 500}
                rows={3}
              />
            </label>
            {isAsset && (
              <label>
                Category
                <select
                  name="categoryId"
                  defaultValue={
                    item && isAssetRecord(item) ? item.categoryId : ""
                  }
                  required
                >
                  <option value="" disabled>
                    Select a category
                  </option>
                  {categories.data?.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </label>
            )}
            {categories.error && isAsset && (
              <ErrorState
                message={categories.error}
                retry={categories.reload}
              />
            )}{" "}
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
                onClick={close}
              >
                Cancel
              </Button>
              <Button disabled={busy}>
                {busy && <Loader2 className="spin" size={16} />}Save{" "}
                {isAsset ? "asset" : "category"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
      <Dialog
        open={!!deleting}
        onOpenChange={(open) => {
          if (!open && !busy) {
            setDeleting(null);
            setError("");
          }
        }}
      >
        <DialogContent>
          <DialogTitle>Delete {deleting?.name}?</DialogTitle>
          <DialogDescription>
            {isAsset
              ? "This asset will be removed from the marketplace. Assets with holdings or transaction history are protected from deletion."
              : "This category will be removed. Categories containing assets are protected from deletion."}
          </DialogDescription>
          {error && (
            <p className="form-error" role="alert">
              {error}
            </p>
          )}
          <div className="dialog-actions">
            <Button
              variant="secondary"
              disabled={busy}
              onClick={() => setDeleting(null)}
            >
              Cancel
            </Button>
            <Button variant="destructive" disabled={busy} onClick={remove}>
              {busy && <Loader2 className="spin" size={16} />}Delete{" "}
              {isAsset ? "asset" : "category"}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </>
  );
}
