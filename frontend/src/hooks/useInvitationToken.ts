import { useEffect } from "react";
import { useLocation, useNavigate } from "react-router";

export const INVITE_PATH = "/invite";
const TOKEN_KEY = "petfeeder.invitation";

/** The token is behind the #, because browsers do not send that part to any server. */
export function invitationLink(token: string) {
  return `${window.location.origin}${INVITE_PATH}#invite=${token}`;
}

/**
 * The token of the invitation someone opened. It moves from the address to the storage of this tab,
 * because logging in goes through another page. The login page puts its own data behind the #.
 */
export function useInvitationToken() {
  const { pathname, hash } = useLocation();
  const navigate = useNavigate();
  const fromLink = pathname === INVITE_PATH ? /^#invite=([\w-]+)$/.exec(hash)?.[1] : undefined;

  useEffect(() => {
    if (!fromLink) return;
    sessionStorage.setItem(TOKEN_KEY, fromLink);
    void navigate(INVITE_PATH, { replace: true });
  }, [fromLink, navigate]);

  return fromLink ?? sessionStorage.getItem(TOKEN_KEY);
}

export function forgetInvitation() {
  sessionStorage.removeItem(TOKEN_KEY);
}
