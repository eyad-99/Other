import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AuthService } from './auth';

export interface TaskItem {
  id: number;
  title: string;
  description?: string;
  userId: string;
  isCompleted: boolean;
  createdAt: string;
}

@Injectable({
  providedIn: 'root'
})
export class TasksService {

  private apiUrl = 'http://localhost:5096/api/tasks';

  constructor(
    private http: HttpClient,
    private auth: AuthService
  ) {}

  private getHeaders(): HttpHeaders {
    return new HttpHeaders({
      Authorization: `Bearer ${this.auth.getToken()}`
    });
  }

  getTasks(): Observable<TaskItem[]> {
    return this.http.get<TaskItem[]>(
      this.apiUrl,
      { headers: this.getHeaders() }
    );
  }

  createTask(title: string, description: string): Observable<TaskItem> {
    return this.http.post<TaskItem>(
      this.apiUrl,
      { title, description },
      { headers: this.getHeaders() }
    );
  }

  completeTask(id: number): Observable<TaskItem> {
    return this.http.put<TaskItem>(
      `${this.apiUrl}/${id}/complete`,
      {},
      { headers: this.getHeaders() }
    );
  }
}