/**
 * The privacy policy and the account deletion instructions, linked from the Google Play listing (it
 * requires both as public web pages). Written per language here rather than in the translation files:
 * they are long texts, not interface labels.
 */

export const CONTACT_EMAIL = 'quites.app@gmail.com';
export const LAST_UPDATED = '2026-12-11';

export interface LegalSection {
  title: string;
  paragraphs: string[];
}

export interface LegalPage {
  title: string;
  intro: string;
  sections: LegalSection[];
}

type Language = 'pt' | 'en' | 'es';

export function legalLanguage(code: string): Language {
  return code.startsWith('pt') ? 'pt' : code.startsWith('es') ? 'es' : 'en';
}

const processors = {
  pt: 'Render (servidores da aplicação, EUA), Neon (banco de dados PostgreSQL, EUA), Cloudflare R2 (armazenamento de fotos e recibos) e Brevo (envio de e-mails, UE).',
  en: 'Render (application servers, USA), Neon (PostgreSQL database, USA), Cloudflare R2 (storage of photos and receipts) and Brevo (e-mail delivery, EU).',
  es: 'Render (servidores de la aplicación, EE. UU.), Neon (base de datos PostgreSQL, EE. UU.), Cloudflare R2 (almacenamiento de fotos y recibos) y Brevo (envío de correos, UE).',
};

export const PRIVACY: Record<Language, LegalPage> = {
  pt: {
    title: 'Política de privacidade',
    intro:
      'Esta política explica quais dados o Quites (app e site para dividir despesas em grupo) coleta, para que usa e como você pode apagá-los.',
    sections: [
      {
        title: 'Quais dados coletamos',
        paragraphs: [
          'Conta: nome, e-mail e senha (guardamos só um hash da senha, nunca a senha em si).',
          'O que você cadastra: grupos, despesas (descrição, valor, data, quem pagou e como foi dividida), pagamentos registrados, recibos anexados, foto de perfil, capa dos grupos e, se você quiser, sua chave Pix.',
          'Dados técnicos necessários para o serviço funcionar: registros de acesso dos servidores (endereço IP, data e hora), usados para segurança e para limitar tentativas de login.',
          'Não usamos anúncios, não vendemos dados e não usamos ferramentas de rastreamento ou análise de terceiros.',
        ],
      },
      {
        title: 'Para que usamos',
        paragraphs: [
          'Para criar e proteger sua conta, enviar códigos de confirmação e de recuperação de senha, e mostrar seus grupos, despesas e saldos.',
          'Quando alguém adiciona você a um grupo pelo e-mail, enviamos um convite para esse e-mail.',
        ],
      },
      {
        title: 'Quem vê seus dados',
        paragraphs: [
          'Os membros dos grupos de que você participa veem seu nome, e-mail, foto e as despesas e pagamentos desses grupos.',
          'Sua chave Pix só aparece para quem tem que pagar você, em grupos em reais.',
          'Usamos estes fornecedores para operar o serviço, que tratam os dados apenas em nosso nome: ' +
            processors.pt,
        ],
      },
      {
        title: 'Segurança',
        paragraphs: [
          'Toda a comunicação é criptografada (HTTPS). Senhas são guardadas com hash (PBKDF2), e os códigos enviados por e-mail também são guardados apenas como hash e expiram em 15 minutos.',
        ],
      },
      {
        title: 'Por quanto tempo guardamos',
        paragraphs: [
          'Enquanto sua conta existir. Ao excluir a conta, apagamos na hora seu e-mail, senha, chave Pix, foto e sessões. Seu nome continua nas despesas antigas dos grupos, para que os saldos dos outros membros continuem corretos; grupos em que você era o último membro são apagados com suas despesas e recibos.',
          'Os dados da demonstração são apagados ao sair dela, ou em até 6 horas.',
        ],
      },
      {
        title: 'Seus direitos',
        paragraphs: [
          'Pela LGPD (e leis parecidas em outros países), você pode pedir acesso, correção ou exclusão dos seus dados. Nome, foto e chave Pix podem ser alterados nas Configurações do app, e a conta pode ser excluída lá mesmo. Para qualquer outro pedido, escreva para o e-mail abaixo.',
        ],
      },
      {
        title: 'Crianças',
        paragraphs: ['O Quites não é destinado a menores de 18 anos.'],
      },
      {
        title: 'Contato',
        paragraphs: [
          `Dúvidas ou pedidos sobre privacidade: ${CONTACT_EMAIL}. Se esta política mudar, a data abaixo é atualizada.`,
        ],
      },
    ],
  },
  en: {
    title: 'Privacy policy',
    intro:
      'This policy explains what data Quites (an app and website to split group expenses) collects, what it is used for and how you can delete it.',
    sections: [
      {
        title: 'What we collect',
        paragraphs: [
          'Account: name, e-mail and password (only a hash of the password is stored, never the password itself).',
          'What you add: groups, expenses (description, amount, date, who paid and how it was split), recorded payments, attached receipts, profile photo, group covers and, if you choose, your Pix key.',
          'Technical data the service needs: server access logs (IP address, date and time), used for security and to limit login attempts.',
          'We show no ads, sell no data and use no third-party tracking or analytics tools.',
        ],
      },
      {
        title: 'What we use it for',
        paragraphs: [
          'To create and protect your account, send confirmation and password reset codes, and show your groups, expenses and balances.',
          'When someone adds you to a group by e-mail, we send an invitation to that address.',
        ],
      },
      {
        title: 'Who sees your data',
        paragraphs: [
          'Members of the groups you belong to see your name, e-mail, photo, and those groups’ expenses and payments.',
          'Your Pix key is only shown to people who owe you money, in groups in Brazilian reais.',
          'These providers operate the service and process data only on our behalf: ' +
            processors.en,
        ],
      },
      {
        title: 'Security',
        paragraphs: [
          'All traffic is encrypted (HTTPS). Passwords are stored hashed (PBKDF2); e-mailed codes are also stored only as hashes and expire after 15 minutes.',
        ],
      },
      {
        title: 'How long we keep it',
        paragraphs: [
          'As long as your account exists. When you delete your account, your e-mail, password, Pix key, photo and sessions are erased right away. Your name stays on the groups’ past expenses so the other members’ balances stay correct; groups where you were the last member are deleted with their expenses and receipts.',
          'Demo data is deleted when you leave the demo, or within 6 hours.',
        ],
      },
      {
        title: 'Your rights',
        paragraphs: [
          'Under the LGPD (Brazil), the GDPR and similar laws, you can ask to access, correct or delete your data. Name, photo and Pix key can be changed in the app’s Settings, where the account can also be deleted. For anything else, write to the address below.',
        ],
      },
      {
        title: 'Children',
        paragraphs: ['Quites is not intended for anyone under 18.'],
      },
      {
        title: 'Contact',
        paragraphs: [
          `Privacy questions or requests: ${CONTACT_EMAIL}. If this policy changes, the date below is updated.`,
        ],
      },
    ],
  },
  es: {
    title: 'Política de privacidad',
    intro:
      'Esta política explica qué datos recoge Quites (app y sitio para dividir gastos en grupo), para qué se usan y cómo puedes borrarlos.',
    sections: [
      {
        title: 'Qué datos recogemos',
        paragraphs: [
          'Cuenta: nombre, correo y contraseña (solo guardamos un hash de la contraseña, nunca la contraseña).',
          'Lo que registras: grupos, gastos (descripción, importe, fecha, quién pagó y cómo se dividió), pagos registrados, recibos adjuntos, foto de perfil, portadas de grupos y, si quieres, tu clave Pix.',
          'Datos técnicos necesarios para el servicio: registros de acceso de los servidores (dirección IP, fecha y hora), usados por seguridad y para limitar intentos de inicio de sesión.',
          'No mostramos anuncios, no vendemos datos y no usamos herramientas de seguimiento o análisis de terceros.',
        ],
      },
      {
        title: 'Para qué los usamos',
        paragraphs: [
          'Para crear y proteger tu cuenta, enviar códigos de confirmación y de recuperación de contraseña, y mostrar tus grupos, gastos y saldos.',
          'Cuando alguien te agrega a un grupo por correo, enviamos una invitación a esa dirección.',
        ],
      },
      {
        title: 'Quién ve tus datos',
        paragraphs: [
          'Los miembros de tus grupos ven tu nombre, correo, foto y los gastos y pagos de esos grupos.',
          'Tu clave Pix solo se muestra a quien te debe dinero, en grupos en reales brasileños.',
          'Estos proveedores operan el servicio y tratan los datos solo en nuestro nombre: ' +
            processors.es,
        ],
      },
      {
        title: 'Seguridad',
        paragraphs: [
          'Toda la comunicación está cifrada (HTTPS). Las contraseñas se guardan con hash (PBKDF2); los códigos enviados por correo también se guardan solo como hash y caducan en 15 minutos.',
        ],
      },
      {
        title: 'Cuánto tiempo los guardamos',
        paragraphs: [
          'Mientras exista tu cuenta. Al eliminarla, se borran al instante tu correo, contraseña, clave Pix, foto y sesiones. Tu nombre sigue en los gastos anteriores de los grupos para que los saldos de los demás sigan correctos; los grupos donde eras el último miembro se eliminan con sus gastos y recibos.',
          'Los datos de la demostración se borran al salir de ella, o en un máximo de 6 horas.',
        ],
      },
      {
        title: 'Tus derechos',
        paragraphs: [
          'Según la LGPD (Brasil), el RGPD y leyes similares, puedes pedir acceso, corrección o eliminación de tus datos. Nombre, foto y clave Pix se cambian en los Ajustes de la app, donde también puedes eliminar la cuenta. Para cualquier otra solicitud, escribe a la dirección de abajo.',
        ],
      },
      {
        title: 'Menores',
        paragraphs: ['Quites no está dirigido a menores de 18 años.'],
      },
      {
        title: 'Contacto',
        paragraphs: [
          `Dudas o solicitudes de privacidad: ${CONTACT_EMAIL}. Si esta política cambia, se actualiza la fecha de abajo.`,
        ],
      },
    ],
  },
};

export const DELETION: Record<Language, LegalPage> = {
  pt: {
    title: 'Excluir sua conta do Quites',
    intro:
      'Você pode excluir sua conta do Quites e os dados ligados a ela a qualquer momento, pelo app ou por este site, sem precisar instalar nada.',
    sections: [
      {
        title: 'Pelo app ou pelo site',
        paragraphs: [
          '1. Entre na sua conta (no app ou em quites-web.onrender.com).',
          '2. Toque na sua foto, no canto de cima, para abrir as Configurações.',
          '3. No fim da página, toque em "Excluir conta", digite sua senha e confirme.',
        ],
      },
      {
        title: 'Sem acesso à conta',
        paragraphs: [
          `Esqueceu a senha? Use "Esqueci minha senha" na tela de login. Se não tiver mais acesso ao e-mail, peça a exclusão escrevendo de qualquer endereço para ${CONTACT_EMAIL}, informando o e-mail da conta. Respondemos em até 7 dias.`,
        ],
      },
      {
        title: 'O que é apagado',
        paragraphs: [
          'Na hora: seu e-mail, senha, chave Pix, foto de perfil e todas as sessões abertas. Grupos em que você era o único membro são apagados com suas despesas, recibos e capas.',
          'O que fica: seu nome nas despesas e pagamentos antigos dos grupos com outros membros, para que os saldos deles continuem certos. Se você gerenciava um grupo, outro membro assume.',
        ],
      },
    ],
  },
  en: {
    title: 'Delete your Quites account',
    intro:
      'You can delete your Quites account and its data at any time, in the app or on this website, without installing anything.',
    sections: [
      {
        title: 'In the app or on the website',
        paragraphs: [
          '1. Log in (in the app or at quites-web.onrender.com).',
          '2. Tap your picture at the top to open Settings.',
          '3. At the bottom of the page, tap "Delete account", type your password and confirm.',
        ],
      },
      {
        title: 'No access to your account',
        paragraphs: [
          `Forgot your password? Use "Forgot my password" on the login screen. If you no longer have access to the e-mail, write from any address to ${CONTACT_EMAIL} with the account’s e-mail to ask for deletion. We answer within 7 days.`,
        ],
      },
      {
        title: 'What is deleted',
        paragraphs: [
          'Right away: your e-mail, password, Pix key, profile photo and every open session. Groups where you were the only member are deleted with their expenses, receipts and covers.',
          'What stays: your name on past expenses and payments of groups with other members, so their balances stay correct. If you managed a group, another member takes over.',
        ],
      },
    ],
  },
  es: {
    title: 'Eliminar tu cuenta de Quites',
    intro:
      'Puedes eliminar tu cuenta de Quites y sus datos cuando quieras, en la app o en este sitio, sin instalar nada.',
    sections: [
      {
        title: 'En la app o en el sitio',
        paragraphs: [
          '1. Inicia sesión (en la app o en quites-web.onrender.com).',
          '2. Toca tu foto, arriba, para abrir los Ajustes.',
          '3. Al final de la página, toca "Eliminar cuenta", escribe tu contraseña y confirma.',
        ],
      },
      {
        title: 'Sin acceso a la cuenta',
        paragraphs: [
          `¿Olvidaste la contraseña? Usa "Olvidé mi contraseña" en el inicio de sesión. Si ya no tienes acceso al correo, escribe desde cualquier dirección a ${CONTACT_EMAIL} con el correo de la cuenta para pedir la eliminación. Respondemos en un máximo de 7 días.`,
        ],
      },
      {
        title: 'Qué se elimina',
        paragraphs: [
          'Al instante: tu correo, contraseña, clave Pix, foto de perfil y todas las sesiones abiertas. Los grupos donde eras el único miembro se eliminan con sus gastos, recibos y portadas.',
          'Qué queda: tu nombre en los gastos y pagos anteriores de grupos con otros miembros, para que sus saldos sigan correctos. Si administrabas un grupo, otro miembro toma el control.',
        ],
      },
    ],
  },
};
