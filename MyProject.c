char TransmitData, ReceiveData;
  unsigned char manual_reset = 0;
  unsigned char mode = 3;
  unsigned char hour = 8;
  unsigned char digit = 0;

  unsigned char uart_flag = 0;
  unsigned char control_source = 0;
  volatile  unsigned char tmr_cnt = 0;
  volatile  unsigned char flag_100ms = 0;
  volatile  unsigned char flag_500ms = 0;
  volatile  unsigned char flag_1s = 0;

  char time_buf[6];
  unsigned char time_idx = 0;
  unsigned char time_rx = 0;
  unsigned char set_timing_rx = 0;
  unsigned char timeR = 5, timeY = 3, timeG = 8;
  unsigned char nextR = 5, nextY = 3, nextG = 8;
  char current_color;
  static char last_color = ' ';
  static char last_7seg = ' ';



  void Timer1_Init() {
      T1CON = 0x31;
      TMR1H = 0x0B;
      TMR1L = 0xDC;
      PIR1.TMR1IF = 0;
      PIE1.TMR1IE = 1;
  }

  void interrupt() {

      // ===== TIMER1 =====
      if (PIR1.TMR1IF) {
          PIR1.TMR1IF = 0;
          TMR1H = 0x0B;
          TMR1L = 0xDC;

          tmr_cnt++;

          flag_100ms = 1;

          if (tmr_cnt % 5 == 0) flag_500ms = 1;
          if (tmr_cnt >= 10) {
              tmr_cnt = 0;
              flag_1s = 1;
          }
      }

      // ===== UART RX =====
      if (PIR1.RCIF) {
          char c = UART1_Read();

          if (c == 'T') {
              time_idx = 0;
              time_rx = 1;
          }
          else if (time_rx) {
              if (c == '#') {
                  time_rx = 0;
                  //===== Hour =====
                  hour = (time_buf[0] - '0') * 10 + (time_buf[1] - '0');
                  uart_flag = 0;
              } else {
                  if (time_idx < 6) time_buf[time_idx++] = c;
              }
          }
          else {
              ReceiveData = c;
              uart_flag = 1;
              if (c == 'U') control_source = 1;
              if (c == 'M') control_source = 0;
          }

          if (c == 'S') {
              time_idx = 0;
              set_timing_rx = 1;
          }
          else if (set_timing_rx) {
              if (c == '#') {
                 set_timing_rx = 0;
                 nextR = time_buf[0] - '0';
                 nextY = time_buf[1] - '0';
                 nextG = time_buf[2] - '0';
              } else {
                 time_buf[time_idx++] = c;
              }
          }
      }
  }

  unsigned char set_code[10] = {
    0xC0, 0xF9, 0xA4, 0xB0, 0x99,
    0x92, 0x82, 0xF8, 0x80, 0x90
  };

  void MANUAL() {
     static unsigned char local_step = 0;
     static unsigned char current_digit;

     if(!flag_1s) return;
     flag_1s = 0;
     if (manual_reset || local_step >= (timeR + timeY + timeG)) {
          timeR = nextR;
          timeY = nextY;
          timeG = nextG;
          local_step = 0;
          manual_reset = 0;
      }

      LATC = 0x00;

     if(local_step < timeG) {
          LATC2_bit = 1;
          digit = timeG - local_step;
          current_color = 'g';
      } else if(local_step < (timeG + timeY)) {
          LATC1_bit = 1;
          digit = (timeG + timeY) - local_step;
          current_color = 'y';
      } else if(local_step < (timeR + timeY + timeG)) {
          LATC0_bit = 1;
          digit = (timeR + timeY + timeG) - local_step;
          current_color = 'r';
      }

      if(current_color != last_color) {
          UART1_Write(current_color);
          last_color = current_color;
      }

      current_digit = digit + '0';
      UART1_Write(current_digit);
      last_7seg = current_digit;
      LATD = set_code[digit];
      local_step++;
  }

  void MODE1() {
     LATC0_bit = 1;
     LATC1_bit = 0;
     LATC2_bit = 0;
     LATD = 0xFF;
     digit = 0;

      if (last_color != 'r') {
          UART1_Write('r');
          last_color = 'r';
      }
      if (last_7seg != 'b') {
          UART1_Write('b');
          last_7seg = 'b';
      }
  }

  void MODE2() {
     LATC0_bit = 0;
     LATC2_bit = 0;
     LATD = 0xFF;

     if (last_7seg != 'b') {
          UART1_Write('b');
          last_7seg = 'b';
      }

     if (!flag_500ms) return;
     flag_500ms = 0;
     LATC1_bit = ~LATC1_bit;
     if (LATC1_bit) {
          UART1_Write('y');
          last_color = 'y';
      } else {
          UART1_Write('n');
          last_color = 'n';
      }
  }

  void MODE3() {
       if(hour >= 5 && hour < 22) {
               MANUAL();
       } else {
               MODE2();
       }
  }

  void main() {
       ADCON1 = 0x0F;

       PORTB = 0x00;
       TRISB0_bit = 1;
       TRISB1_bit = 1;
       TRISB2_bit = 1;
       TRISB3_bit = 1;
       TRISB4_bit = 1;
       INTCON2.RBPU = 0;

       PORTC = 0x00;
       TRISC0_bit = 0;
       TRISC1_bit = 0;
       TRISC2_bit = 0;

       PORTE = 0x00;
       LATE = 0x00;
       TRISE0_bit = 0;

       PORTD = 0x00;
       TRISD = 0x00;

       UART1_Init(9600);
       Timer1_Init();

       RCIE_bit = 1;   // cho phep dung ngat
       PEIE_bit = 1;
       GIE_bit  = 1;

       while(1) {
       // ===== UART COMMAND =====
          if (uart_flag == 1) {
              if (control_source == 1) {
                  switch (ReceiveData) {
                      case 'Q': mode = 1; manual_reset = 1; UART1_Write('B'); break;
                      case 'W': mode = 2; manual_reset = 1; UART1_Write('O'); break;
                      case 'E': mode = 3; manual_reset = 1; UART1_Write('P'); break;
                  }
              }
              uart_flag = 0;
          }

          // ===== BUTTON MODE =====
          if (control_source == 0) {
              if (Button(&PORTB, 0, 10, 0)) { while(Button(&PORTB,0,10,0)); UART1_Write('B'); mode = 1; }
              if (Button(&PORTB, 1, 10, 0)) { while(Button(&PORTB,1,10,0)); UART1_Write('O'); mode = 2; }
              if (Button(&PORTB, 2, 10, 0)) { while(Button(&PORTB,2,10,0)); UART1_Write('P'); mode = 3; }
          }

          switch (mode) {
              case 1: MODE1();  break;
              case 2: MODE2();  break;
              case 3: MODE3();  break;
              default: MODE3(); break;
          }
       }
  }