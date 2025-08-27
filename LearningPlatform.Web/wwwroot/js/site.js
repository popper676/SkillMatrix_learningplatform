// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification

(function(){
	// Theme toggle with localStorage
	const toggle = document.getElementById('themeToggle');
	const applyTheme = t => {
		if(!t){ document.body.classList.remove('theme-dark'); return; }
		if(t === 'dark') document.body.classList.add('theme-dark');
		else document.body.classList.remove('theme-dark');
	};
	const saved = localStorage.getItem('theme');
	if(saved) applyTheme(saved);
	if(toggle){
		// Set initial icon
		const isDark = document.body.classList.contains('theme-dark');
		toggle.textContent = isDark ? '☀️' : '🌙';
		
		toggle.addEventListener('click', function(){
			const next = document.body.classList.contains('theme-dark') ? 'light' : 'dark';
			localStorage.setItem('theme', next);
			applyTheme(next);
			toggle.textContent = next === 'dark' ? '☀️' : '🌙';
		});
	}

	// Live filter for courses (by data attributes)
	const input = document.querySelector('[data-courses-filter]');
	if(input){
		const items = Array.from(document.querySelectorAll('[data-course-item]'));
		const emptyState = document.getElementById('empty-state');
		const coursesContainer = document.getElementById('courses-container');
		
		input.addEventListener('input', function(){
			const q = input.value.toLowerCase().trim();
			let visibleCount = 0;
			
			items.forEach(function(el){
				const hay = (el.getAttribute('data-title') + ' ' + (el.getAttribute('data-desc')||'')).toLowerCase();
				const isVisible = hay.includes(q);
				el.style.display = isVisible ? '' : 'none';
				if(isVisible) visibleCount++;
			});
			
			// Show/hide empty state
			if(visibleCount === 0 && q.length > 0) {
				emptyState.style.display = 'block';
				coursesContainer.style.display = 'none';
			} else {
				emptyState.style.display = 'none';
				coursesContainer.style.display = 'flex';
			}
		});
	}

	// Toast close
	const toast = document.getElementById('app-toast');
	if(toast){
		const closer = toast.querySelector('.toast-close');
		if(closer){ closer.addEventListener('click', function(){ toast.remove(); }); }
		setTimeout(function(){ if(document.body.contains(toast)) toast.remove(); }, 5200);
	}

	// Enhanced Course Browse Page Functionality
	initializeCoursePage();
})();

// Enhanced Course Page Initialization
function initializeCoursePage() {
	// Counter Animation
	initializeCounters();
	
	// Loading Animation
	initializeLoadingAnimation();
	
	// Enhanced Search Effects
	initializeSearchEffects();
	
	// Course Card Interactions
	initializeCourseCards();
	
	// Particle Effects
	initializeParticleEffects();
}

// Counter Animation
function initializeCounters() {
	const counters = document.querySelectorAll('.counter');
	
	const animateCounter = (counter) => {
		const target = parseInt(counter.getAttribute('data-target'));
		const duration = 2000; // 2 seconds
		const step = target / (duration / 16); // 60fps
		let current = 0;
		
		const timer = setInterval(() => {
			current += step;
			if (current >= target) {
				current = target;
				clearInterval(timer);
			}
			counter.textContent = Math.floor(current);
		}, 16);
	};
	
	// Intersection Observer for counter animation
	const observer = new IntersectionObserver((entries) => {
		entries.forEach(entry => {
			if (entry.isIntersecting) {
				animateCounter(entry.target);
				observer.unobserve(entry.target);
			}
		});
	}, { threshold: 0.5 });
	
	counters.forEach(counter => observer.observe(counter));
}

// Loading Animation
function initializeLoadingAnimation() {
	const loadingOverlay = document.getElementById('loading-overlay');
	
	if (loadingOverlay) {
		// Show loading on page load
		loadingOverlay.classList.add('show');
		
		// Hide loading after content is ready
		window.addEventListener('load', () => {
			setTimeout(() => {
				loadingOverlay.classList.remove('show');
			}, 1000);
		});
		
		// Hide loading if page is already loaded
		if (document.readyState === 'complete') {
			setTimeout(() => {
				loadingOverlay.classList.remove('show');
			}, 500);
		}
	}
}

// Enhanced Search Effects
function initializeSearchEffects() {
	const searchInput = document.querySelector('.search-input-enhanced');
	const searchRipple = document.querySelector('.search-ripple');
	
	if (searchInput && searchRipple) {
		searchInput.addEventListener('focus', () => {
			searchRipple.style.animation = 'ripple 2s infinite';
		});
		
		searchInput.addEventListener('blur', () => {
			searchRipple.style.animation = 'none';
		});
		
		// Add typing effect
		searchInput.addEventListener('input', (e) => {
			if (e.target.value.length > 0) {
				searchInput.style.transform = 'translateY(-2px)';
			} else {
				searchInput.style.transform = 'translateY(0)';
			}
		});
	}
}

// Course Card Interactions
function initializeCourseCards() {
	const courseCards = document.querySelectorAll('.course-card');
	
	courseCards.forEach(card => {
		// Add hover sound effect (optional)
		card.addEventListener('mouseenter', () => {
			card.style.transform = 'translateY(-15px) scale(1.02)';
		});
		
		card.addEventListener('mouseleave', () => {
			card.style.transform = 'translateY(0) scale(1)';
		});
		
		// Add click ripple effect
		card.addEventListener('click', (e) => {
			if (e.target.tagName === 'A') return; // Don't add ripple to links
			
			const ripple = document.createElement('div');
			ripple.className = 'click-ripple';
			ripple.style.cssText = `
				position: absolute;
				border-radius: 50%;
				background: rgba(37, 99, 235, 0.3);
				transform: scale(0);
				animation: click-ripple 0.6s linear;
				pointer-events: none;
				z-index: 1000;
			`;
			
			const rect = card.getBoundingClientRect();
			const size = Math.max(rect.width, rect.height);
			const x = e.clientX - rect.left - size / 2;
			const y = e.clientY - rect.top - size / 2;
			
			ripple.style.width = ripple.style.height = size + 'px';
			ripple.style.left = x + 'px';
			ripple.style.top = y + 'px';
			
			card.appendChild(ripple);
			
			setTimeout(() => {
				ripple.remove();
			}, 600);
		});
	});
}

// Particle Effects
function initializeParticleEffects() {
	const particles = document.querySelectorAll('.particle');
	
	particles.forEach((particle, index) => {
		// Add random movement
		setInterval(() => {
			const randomX = (Math.random() - 0.5) * 20;
			const randomY = (Math.random() - 0.5) * 20;
			particle.style.transform = `translate(${randomX}px, ${randomY}px)`;
		}, 3000 + index * 500);
		
		// Add glow effect
		particle.style.boxShadow = `0 0 10px var(--primary)`;
	});
}

// Add CSS for click ripple animation
const style = document.createElement('style');
style.textContent = `
	@keyframes click-ripple {
		to {
			transform: scale(4);
			opacity: 0;
		}
	}
	
	.click-ripple {
		position: absolute;
		border-radius: 50%;
		background: rgba(37, 99, 235, 0.3);
		transform: scale(0);
		animation: click-ripple 0.6s linear;
		pointer-events: none;
		z-index: 1000;
	}
`;
document.head.appendChild(style);

// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
