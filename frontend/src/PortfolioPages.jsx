import photo from '../../images/sergio.jpg';

export function PageHeader({ title, description, profile = false }) {
  return <header className="page-header">
    {profile ? <div className="header-profiel">
      <img className="profiel-foto" src={photo} alt="Foto van Sergio Mendez" />
      <div><h1>{title}</h1><p>{description}</p></div>
    </div> : <div><h1>{title}</h1>{description && <p>{description}</p>}</div>}
  </header>;
}

const skills = [
  'HTML5', 'CSS3', 'JavaScript', 'Java', 'Python', 'Git & GitHub', 'Responsive Design',
  'Toegankelijkheid (WCAG)', 'VS Code', 'Command Line', 'SQL (basis)',
];

export function AboutPage() {
  return <>
    <PageHeader profile title="Sergio Mendez" description="Software developer in opleiding — ROC, Software Development" />
    <div className="wrap">
      <section>
        <h2>Vaardigheden</h2>
        <p>Talen, tools en concepten die ik gebruik of aan het leren ben:</p>
        <ul className="vaardigheden">{skills.map(skill => <li key={skill}>{skill}</li>)}</ul>
      </section>
      <section>
        <h2>Over mij</h2>
        <p>Ik studeer Software Development en ben bezig met het leren bouwen van webapplicaties. Ik vind het leuk om te begrijpen hoe het web werkt en maak graag dingen die goed werken.</p>
        <p>Op deze site vind je mijn projecten en een blog waar ik schrijf over wat ik leer.</p>
      </section>
      <section>
        <h2>Achtergrond</h2>
        <p>Ik ben opgegroeid met een interesse in technologie en begon als tiener met kleine scriptjes en simpele websites. Nu richt ik me op complete webapplicaties.</p>
        <p>Momenteel volg ik de opleiding <strong>Software Development</strong> aan het ROC. Elk semester werk ik aan praktijkopdrachten die aansluiten op de industrie.</p>
      </section>
      <section>
        <h2>Doelen</h2>
        <p>Ik wil mijn vaardigheden als software developer verder ontwikkelen en uiteindelijk een carrière opbouwen in de IT.</p>
      </section>
    </div>
  </>;
}

export function ContactPage() {
  return <>
    <PageHeader title="Contact" description="Meer weten over mijn projecten?" />
    <section className="wrap">
      <h2>Contact via GitHub</h2>
      <p>Je vindt mijn profiel en repositories op <a href="https://github.com/SergioMendez5">GitHub</a>.</p>
    </section>
  </>;
}
