import { useEffect, useRef } from "react";
import { useLocation, useNavigationType } from "react-router";

/** Another page starts at the top, for the eyes, the keyboard and a screen reader. */
export function usePageFocus() {
  const { pathname } = useLocation();
  const isBack = useNavigationType() === "POP";
  const main = useRef<HTMLElement>(null);
  const previous = useRef(pathname);

  useEffect(() => {
    if (previous.current === pathname) return;
    previous.current = pathname;
    main.current?.focus({ preventScroll: true });
    // Going back returns to where the user was, and the browser does that.
    if (!isBack) window.scrollTo(0, 0);
  }, [pathname, isBack]);

  return main;
}
