/** ClientResponse de la API. Lo usan Clientes y Procesos de caja (contratos). */
export interface Client {
  id: number;
  names: string;
  lastnames: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateClientRequest {
  names: string;
  lastnames: string;
  identification: string;
  email: string;
  phoneNumber: string;
  address: string;
  referenceAddress: string;
}

export type UpdateClientRequest = Omit<CreateClientRequest, 'identification'>;

export const CLIENT_BULK_COLUMNS = ['names', 'lastnames', 'identification', 'email', 'phonenumber', 'address', 'referenceaddress'];
