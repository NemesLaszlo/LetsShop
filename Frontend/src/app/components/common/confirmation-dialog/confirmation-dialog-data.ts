export interface ConfirmationDialogData {
  title: string;
  text: string;
  /** Says what happens: "Delete brand", not "OK". */
  confirm: string;
  cancel?: string;
  /** For something that cannot be undone. */
  danger?: boolean;
}
