
import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from './services/auth';
import { TasksService, TaskItem } from './services/tasks';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  isRegister = false;
  isLoggedIn = false;
  private connection?: HubConnection;
notification = '';

  email = '';
  password = '';

  title = '';
  description = '';

  tasks: TaskItem[] = [];

  message = '';
  error = '';

  constructor(
    private auth: AuthService,
    private tasksService: TasksService,
      private cdr: ChangeDetectorRef

  ) {}

  ngOnInit() {
    this.isLoggedIn = !!this.auth.getToken();

    if (this.isLoggedIn) {
      this.loadTasks();
          this.connectSignalR();

    }
  }

  submit() {
    console.log('Submit clicked');
    this.message = '';
    this.error = '';

    if (this.isRegister) {
      this.auth.register(this.email, this.password).subscribe({
        next: (response) => {
          this.message = response;
          this.isRegister = false;
          this.password = '';
        },
        error: (err: any) => {
          this.error = typeof err.error === 'string'
            ? err.error
            : JSON.stringify(err.error);
        }
      });
    } else {
      this.auth.login(this.email, this.password).subscribe({
        next: (response) => {
          this.auth.saveToken(response.token);
          this.isLoggedIn = true;
          this.cdr.markForCheck();
          this.connectSignalR();
          this.loadTasks();
        },
        error: () => {
          this.error = 'Invalid email or password';
        }
      });
    }
  }

loadTasks() {
  this.tasksService.getTasks().subscribe({
    next: (tasks) => {
      this.tasks = tasks;
      this.cdr.markForCheck();
    },
    error: () => {
      this.error = 'Failed to load tasks';
      this.cdr.markForCheck();
    }
  });
}

  createTask() {
    console.log('Create task clicked');
    this.tasksService.createTask(this.title, this.description).subscribe({
      next: () => {
        this.title = '';
        this.description = '';
        this.loadTasks();
          this.cdr.markForCheck();

      },
      error: () => this.error = 'Failed to create task'
    });
  }

  completeTask(id: number) {
    this.tasksService.completeTask(id).subscribe({
      next: () => this.loadTasks(),
      error: () => this.error = 'Failed to complete task'
    });
  }

  logout() {
    this.auth.logout();
    this.isLoggedIn = false;
    this.tasks = [];
    this.email = '';
    this.password = '';
    this.message = '';
    this.error = '';
  }
  async connectSignalR() {
 this.connection = new HubConnectionBuilder()
  .withUrl('http://localhost:5027/notifications', {
    accessTokenFactory: () => this.auth.getToken() ?? ''
  })
  .withAutomaticReconnect()
  .build();

  this.connection.on('ReceiveNotification', (message: string) => {
    this.notification = message;
    console.log('SignalR notification:', message);
      this.cdr.markForCheck();

  });

  try {
    await this.connection.start();
    console.log('Connected to SignalR!');
  } catch (error) {
    console.error('SignalR connection failed:', error);
  }
}
}
