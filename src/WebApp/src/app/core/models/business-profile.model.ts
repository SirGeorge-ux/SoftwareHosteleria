/**
 * Modelo de datos del perfil fiscal del establecimiento (Stream A — VeriFactu).
 * Estos datos se estampan en cada ticket legal como snapshot inmutable.
 */
export interface BusinessProfile {
  id: string;
  razonSocial: string;
  cifNif: string;
  direccionFiscal: string;
  codigoPostal: string;
  ciudad: string;
  provincia: string;
  pais: string;
  serieFactura: string;
  serieFacturaSimplificada: string;
  ivaPorDefecto: number;
}

/**
 * Request para crear o actualizar el perfil fiscal.
 * El backend valida CIF/NIF con regex español estricto.
 */
export interface UpdateBusinessProfileRequest {
  razonSocial: string;
  cifNif: string;
  direccionFiscal: string;
  codigoPostal: string;
  ciudad: string;
  provincia: string;
  pais: string;
  serieFactura: string;
  serieFacturaSimplificada: string;
  ivaPorDefecto: number;
}
