/** Plan de internet con sus equipos (ServiceResponse). */
export interface IspService {
  id: number;
  name: string;
  description: string;
  speedMbps: number;
  price: number;
  devices: string[];
}

export type SaveServiceRequest = Omit<IspService, 'id'>;
