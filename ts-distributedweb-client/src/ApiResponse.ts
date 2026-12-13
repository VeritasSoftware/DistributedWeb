import { v4 as uuidv4 } from 'uuid';

export class ApiResponse {
    responseId: string = uuidv4();
    response?: any;
}