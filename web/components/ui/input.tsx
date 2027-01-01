import * as React from "react"
import { cn } from "@/lib/utils"

function Input({ className, type, ...props }: React.ComponentProps<"input">) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(
        "h-14 w-full min-w-0 rounded-none border-0 border-b-[3px] border-input bg-transparent px-0 py-1 text-[1.3125rem] font-semibold caret-pessego transition-[border-color] focus:border-pessego focus-visible:outline-none selection:bg-primary selection:text-primary-foreground file:inline-flex file:h-7 file:border-0 file:bg-transparent file:text-sm file:font-medium file:text-foreground placeholder:font-normal placeholder:text-muted-foreground disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50",
        "aria-invalid:border-pessego",
        className
      )}
      {...props}
    />
  )
}

export { Input }
