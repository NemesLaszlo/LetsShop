import { ErrorCode } from '../../api/error-code';

type Details = Record<string, unknown>;

/**
 * What a person reads for each error of the server: what happened, and what to do next where that is not obvious. A text that
 * depends on the details of the error is a function.
 */
export const errorTexts: Record<ErrorCode, string | ((details: Details) => string)> = {
  Unexpected: 'Something went wrong. Try again.',
  InvalidInput: 'Some of the values are not valid.',
  LoginRequired: 'Please sign in again.',
  Forbidden: 'You do not have permission to do this.',
  NotFound: 'This does not exist, or it was deleted.',
  TooManyRequests: 'Too many attempts. Wait a moment and try again.',
  FileStoreUnavailable:
    'Pictures and files cannot be reached at the moment. Try again in a few minutes.',

  ProductNotFound: 'The shop does not have this product any more.',
  BrandNotFound: 'This brand does not exist any more. Choose another one.',
  ProductTypeNotFound: 'This type does not exist any more. Choose another one.',
  NameTaken: 'This name is already there. Choose another one.',
  BrandInUse: 'Products still use this brand. Give them another one first.',
  ProductTypeInUse: 'Products still use this type. Give them another one first.',
  StockWouldBeNegative: 'There are fewer in stock than you want to take away.',
  PictureNotFound: 'This picture does not exist any more.',
  PictureTooLarge: 'The file of this picture is too large.',
  PictureNotAPicture:
    'This file is not a picture that can be used. Choose a JPEG, PNG or WebP file.',
  PictureTooManyPixels: 'This picture is too large. Choose one with fewer pixels.',
  PictureLimitReached: 'This product has as many pictures as it can have. Remove one first.',
  PictureBusy: 'Too many pictures are being processed. Try again in a few seconds.',

  NotEnoughStock: ({ available }) => {
    if (typeof available !== 'number') return 'Some of the products are not in stock any more.';
    if (available === 0) return 'This product is sold out.';
    return `Only ${available} in stock.`;
  },
  BasketFull: 'Your basket is full. Order what is in it first, or remove something.',
  BasketEmpty: 'Your basket is empty.',
  ProductUnavailable: 'A product in your basket is not sold any more. Remove it to go on.',
  AddressNotFound: 'This address does not exist any more. Choose another one.',
  AddressLimitReached: 'You have saved as many addresses as you can. Delete one first.',
  CountryNotServed: 'The shop does not ship to this country. Choose another address.',
  DeliveryMethodNotFound: 'This delivery method is not offered any more. Choose another one.',
  TotalChanged: 'A price has changed. Look at the new total before you order.',
  CheckoutUsed: 'This order was already placed. You find it under "Orders".',
  CheckoutBusy: 'Another order of yours is being placed. Wait a moment and try again.',

  OrderNotFound: 'This order does not exist.',
  OrderWrongStatus: 'The order has changed in the meantime. Reload the page.',
  OrderOfOtherMode:
    'This order was placed with other payment settings, so its payment cannot be changed.',
  PaymentsNotConfigured: 'Payments are not set up yet.',
  PaymentInProgress: 'The bank is still working on the payment. Look again in a few minutes.',
  PaymentUnavailable:
    'The payment service does not answer. Nothing was charged. Try again in a few minutes.',
  AmountTooSmall: 'The total is too small to be paid by card.',
  RefundTooHigh: 'This is more than can still be paid back.',
  RefundDisputed: 'The customer disputes this payment, so it cannot be paid back here.',

  WrongPassword:
    'The user name or the password is wrong. After several wrong tries, wait 15 minutes.',
  InvalidToken: 'This link was used before or is too old. Ask for a new one.',
  EmailNotConfirmed: 'Confirm your email address first. The link is in the email you got.',
  UserNameTaken: 'This user name is taken.',
  EmailTaken: 'Another account has this email address.',
  DeletionBusy:
    'Something changed while the account was being deleted. It is still there. Try again.',
};

/** Undefined for a code that this version of the pages does not know. */
export function errorText(code: string | null, details: Details): string | undefined {
  if (!code || !Object.hasOwn(errorTexts, code)) return undefined;
  const text = errorTexts[code as ErrorCode];
  return typeof text === 'string' ? text : text(details);
}
