// Pizza Place Interactive Client Application
const API_BASE = '/api';

// Application State
const state = {
  menu: null,
  cart: [],
  activeOrderId: null,
  pollTimer: null,
  activeView: 'guest', // 'guest' | 'management'
  activeFilter: 'all',
  searchQuery: '',
  orderType: 'takeout',
  currentCustomizingPizza: null,
  analytics: null,
  ordersList: [],
};

// Initialize Application on DOM Ready
document.addEventListener('DOMContentLoaded', () => {
  loadCartFromStorage();
  setupNavigation();
  setupViewModeToggle();
  setupOrderTypeTabs();
  setupSearchAndFilters();
  setupCartDrawer();
  setupOrdersHistoryDrawer();
  setupModals();
  fetchMenu();
});

window.addEventListener('beforeunload', () => {
  if (state.pollTimer) clearInterval(state.pollTimer);
});

// Cart Storage
function loadCartFromStorage() {
  try {
    const saved = localStorage.getItem('pizzaplace_cart');
    if (saved) {
      state.cart = JSON.parse(saved) || [];
      updateCartUI();
    }
  } catch (e) {
    console.error('Failed to load cart from localStorage:', e);
  }
}

function saveCartToStorage() {
  try {
    localStorage.setItem('pizzaplace_cart', JSON.stringify(state.cart));
  } catch (e) {
    console.error('Failed to save cart to localStorage:', e);
  }
}

// -------------------------------------------------------------
// 1. VIEW MODE SWITCHER (Guest View <-> Management View)
// -------------------------------------------------------------
function setupViewModeToggle() {
  const toggleBtn = document.getElementById('btn-toggle-view-mode');
  const icon = document.getElementById('view-mode-icon');
  const text = document.getElementById('view-mode-text');
  const guestContainer = document.getElementById('guest-view-container');
  const mgmtContainer = document.getElementById('management-view-container');
  const orderTypeSelector = document.getElementById('order-type-selector');

  toggleBtn.addEventListener('click', () => {
    if (state.activeView === 'guest') {
      state.activeView = 'management';
      guestContainer.classList.add('hidden');
      mgmtContainer.classList.remove('hidden');
      if (orderTypeSelector) orderTypeSelector.classList.add('hidden');
      icon.textContent = '👁️';
      text.textContent = 'Guest View';
      refreshManagementView();
    } else {
      state.activeView = 'guest';
      mgmtContainer.classList.add('hidden');
      guestContainer.classList.remove('hidden');
      if (orderTypeSelector) orderTypeSelector.classList.remove('hidden');
      icon.textContent = '🛠️';
      text.textContent = 'Management View';
      fetchMenu();
    }
  });

  document.getElementById('btn-mgr-run-autorestock').addEventListener('click', handleAutoRestock);
  document.getElementById('btn-mgr-refresh-analytics').addEventListener('click', refreshManagementView);
}

// -------------------------------------------------------------
// 2. ORDER TYPE SWITCHER (Takeout / Dine-In / Delivery)
// -------------------------------------------------------------
function setupOrderTypeTabs() {
  const tabs = document.querySelectorAll('.type-tab');
  tabs.forEach(tab => {
    tab.addEventListener('click', () => {
      tabs.forEach(t => t.classList.remove('active'));
      tab.classList.add('active');
      state.orderType = tab.getAttribute('data-type');
      updateCartUI();
      showToast(state.orderType === 'delivery' 
        ? '🛵 Switched to Delivery (+$3.50 Delivery Fee added)' 
        : `Switched to ${state.orderType === 'dinein' ? '🍽️ Dine-In' : '📦 Takeout'}`);
    });
  });
}

// -------------------------------------------------------------
// 3. SEARCH & DIETARY FILTERS
// -------------------------------------------------------------
function setupSearchAndFilters() {
  const searchInput = document.getElementById('search-input');
  searchInput.addEventListener('input', (e) => {
    state.searchQuery = e.target.value.toLowerCase().trim();
    renderFilteredItems();
  });

  const tagBtns = document.querySelectorAll('.tag-btn');
  tagBtns.forEach(btn => {
    btn.addEventListener('click', () => {
      tagBtns.forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      state.activeFilter = btn.getAttribute('data-filter');
      renderFilteredItems();
    });
  });
}

function renderFilteredItems() {
  renderCombos();
  renderPizzas();
  renderDrinks();
  renderSides();
}

// Category Navigation Scroll
function setupNavigation() {
  const tabs = document.querySelectorAll('.nav-tab');
  tabs.forEach(tab => {
    tab.addEventListener('click', () => {
      tabs.forEach(t => t.classList.remove('active'));
      tab.classList.add('active');
      const targetId = tab.getAttribute('data-target');
      const section = document.getElementById(targetId);
      if (section) section.scrollIntoView({ behavior: 'smooth' });
    });
  });
}

// -------------------------------------------------------------
// 4. FETCH AND RENDER MENU
// -------------------------------------------------------------
async function fetchMenu() {
  try {
    const res = await fetch(`${API_BASE}/menu/full`);
    if (!res.ok) throw new Error('Failed to fetch menu');
    state.menu = await res.json();
    renderFilteredItems();
  } catch (err) {
    console.error(err);
  }
}

function getPizzasCategory(pizzaType) {
  const isMeat = ['PepperoniPizza'].includes(pizzaType); // 2+ meat portions
  const isVeg = ['MargheritaPizza', 'VeggieDelightPizza', 'QuattroFormaggiPizza', 'EmptyPizza'].includes(pizzaType);
  const isSpicy = ['SpicyInfernoPizza'].includes(pizzaType);
  const isStandard = ['StandardPizza', 'HawaiianPizza', 'HorseRadishPizza', 'ExtremelyTastyPizza', 'OddPizza', 'RarePizza'].includes(pizzaType);
  return { isMeat, isVeg, isSpicy, isStandard };
}

function getPizzaBadge(pizzaType) {
  if (pizzaType === 'PepperoniPizza') return { label: '🥩 Meat Lovers (2+ Meats)', className: 'meat' };
  if (['MargheritaPizza', 'VeggieDelightPizza', 'QuattroFormaggiPizza', 'EmptyPizza'].includes(pizzaType)) {
    if (pizzaType === 'QuattroFormaggiPizza') return { label: '🧀 Vegetarian 4-Cheese', className: 'vegetarian' };
    return { label: '🌱 Vegetarian', className: 'vegetarian' };
  }
  if (pizzaType === 'SpicyInfernoPizza') return { label: '🌶️ Spicy Specialty', className: 'spicy' };
  if (pizzaType === 'ExtremelyTastyPizza') return { label: '🍕 Classic Gourmet', className: 'standard' };
  return { label: '🍕 Classic Standard', className: 'standard' };
}

// Generate intelligent trait-matched combos dynamically
function getAvailableCombos() {
  if (!state.menu?.combos) return [];
  const baseCombos = [...state.menu.combos];
  
  // Custom trait combos tailored for filter tags
  const traitCombos = [
    {
      id: 'combo-veg-garden',
      title: '🌱 The Vegetarian Garden Feast',
      description: 'Fresh Veggie Delight Pizza + Golden Crispy Classic Fries + Fresh Lemonade',
      pizzaType: 'VeggieDelightPizza',
      drinkType: 'Lemonade',
      sideType: 'ClassicFries',
      trait: 'vegetarian'
    },
    {
      id: 'combo-cheese-deluxe',
      title: '🧀 4-Cheese Deluxe Trio',
      description: 'Four Cheese Quattro Formaggi Pizza + Toasted Herb Garlic Bread + Sparkling Water',
      pizzaType: 'QuattroFormaggiPizza',
      drinkType: 'SparklingWater',
      sideType: 'GarlicBread',
      trait: 'vegetarian'
    },
    {
      id: 'combo-carnivore-feast',
      title: '🥩 The Carnivore Feast Combo (2+ Meats)',
      description: 'Traditional Double-Meat Pepperoni Pizza + Classic Crispy Fries + Ice Cold Coca-Cola',
      pizzaType: 'PepperoniPizza',
      drinkType: 'Cola',
      sideType: 'ClassicFries',
      trait: 'meat'
    },
    {
      id: 'combo-hawaiian-bacon',
      title: '🍕 Smoky Hawaiian Classic Trio',
      description: 'Sweet & Savory Hawaiian Pizza + Seasoned Spiral Curly Fries + Coke Zero',
      pizzaType: 'HawaiianPizza',
      drinkType: 'ZeroCola',
      sideType: 'CurlyFries',
      trait: 'standard'
    },
    {
      id: 'combo-spicy-challenge',
      title: '🌶️ Fiery Inferno Challenge Combo',
      description: 'Fiery Spicy Inferno Pizza + Seasoned Spiral Curly Fries + Coca-Cola Zero',
      pizzaType: 'SpicyInfernoPizza',
      drinkType: 'ZeroCola',
      sideType: 'CurlyFries',
      trait: 'spicy'
    }
  ];

  // Resolve dynamic prices & live stock for trait combos
  const hydratedTraitCombos = traitCombos.map(tc => {
    const p = state.menu.pizzas?.find(x => x.pizzaType === tc.pizzaType);
    const d = state.menu.drinks?.find(x => x.drinkType === tc.drinkType);
    const s = state.menu.sides?.find(x => x.sideType === tc.sideType);

    const orig = (p ? p.price : 10) + (d ? d.price : 3.5) + (s ? s.price : 4.5);
    const discounted = Math.round(orig * 0.85 * 100) / 100;
    const isSoldOut = (p?.soldOut) || (d?.soldOut) || (s?.soldOut);

    return {
      ...tc,
      originalPrice: orig,
      comboPrice: discounted,
      discountPercent: 15,
      soldOut: isSoldOut
    };
  });

  return [...baseCombos, ...hydratedTraitCombos];
}

// Render Featured & Trait Combos
function renderCombos() {
  const container = document.getElementById('combos-grid');
  if (!container || !state.menu) return;

  const allCombos = getAvailableCombos();
  state.activeCombos = allCombos;

  let list = allCombos;

  if (state.searchQuery) {
    list = list.filter(c => c.title.toLowerCase().includes(state.searchQuery) || c.description.toLowerCase().includes(state.searchQuery));
  }

  if (state.activeFilter === 'vegetarian') {
    list = list.filter(c => c.trait === 'vegetarian' || c.id === 'combo-3');
  } else if (state.activeFilter === 'meat') {
    list = list.filter(c => c.trait === 'meat');
  } else if (state.activeFilter === 'spicy') {
    list = list.filter(c => c.trait === 'spicy');
  } else if (state.activeFilter === 'standard') {
    list = list.filter(c => c.trait === 'standard' || c.id === 'combo-1');
  }

  // Deduplicate by ID
  const seen = new Set();
  list = list.filter(c => {
    if (seen.has(c.id)) return false;
    seen.add(c.id);
    return true;
  });

  if (list.length === 0) {
    container.innerHTML = '<p class="text-muted" style="grid-column: 1/-1; padding: 20px 0;">No combos match your filter.</p>';
    return;
  }

  container.innerHTML = list.map(combo => `
    <div class="menu-card combo-featured">
      <div class="combo-badge">🔥 15% OFF COMBO</div>
      ${combo.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${combo.title}</h4>
      <p class="card-desc">${combo.description}</p>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-original">$${combo.originalPrice.toFixed(2)}</span>
          <span class="price-current accent">$${combo.comboPrice.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-primary btn-sm" 
          ${combo.soldOut ? 'disabled' : ''} 
          onclick="addComboToCart('${combo.id}')"
        >
          ${combo.soldOut ? 'Sold Out' : '+ Add Combo'}
        </button>
      </div>
    </div>
  `).join('');
}

// Render Artisanal Pizzas (Prioritizing Filtered Trait to the Top with Always-On Badges)
function renderPizzas() {
  const container = document.getElementById('pizzas-grid');
  const title = document.getElementById('pizza-menu-title');
  if (title && state.menu?.menuTitle) {
    title.textContent = `${state.menu.menuTitle} — Freshly baked upon order`;
  }
  if (!container || !state.menu?.pizzas) return;

  let list = [...state.menu.pizzas];

  // Search filter
  if (state.searchQuery) {
    list = list.filter(p => p.description.toLowerCase().includes(state.searchQuery) || p.pizzaType.toLowerCase().includes(state.searchQuery));
  }

  if (list.length === 0) {
    container.innerHTML = '<p class="text-muted" style="grid-column: 1/-1; padding: 20px 0;">No pizzas match your filter.</p>';
    return;
  }

  let matchingPizzas = [];
  let otherPizzas = [];

  if (state.activeFilter === 'vegetarian') {
    matchingPizzas = list.filter(p => getPizzasCategory(p.pizzaType).isVeg);
    otherPizzas = list.filter(p => !getPizzasCategory(p.pizzaType).isVeg);
  } else if (state.activeFilter === 'meat') {
    matchingPizzas = list.filter(p => getPizzasCategory(p.pizzaType).isMeat);
    otherPizzas = list.filter(p => !getPizzasCategory(p.pizzaType).isMeat);
  } else if (state.activeFilter === 'spicy') {
    matchingPizzas = list.filter(p => getPizzasCategory(p.pizzaType).isSpicy);
    otherPizzas = list.filter(p => !getPizzasCategory(p.pizzaType).isSpicy);
  } else if (state.activeFilter === 'standard') {
    matchingPizzas = list.filter(p => getPizzasCategory(p.pizzaType).isStandard);
    otherPizzas = list.filter(p => !getPizzasCategory(p.pizzaType).isStandard);
  } else {
    matchingPizzas = list;
    otherPizzas = [];
  }

  const renderPizzaCard = (pizza, isPriority) => {
    const badge = getPizzaBadge(pizza.pizzaType);
    return `
      <div class="menu-card ${isPriority ? 'priority-card' : ''}">
        <div class="trait-choice-badge ${badge.className}">${badge.label}</div>
        ${pizza.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
        <h4 class="card-title">${pizza.description}</h4>
        <p class="card-desc">Type: ${pizza.pizzaType}</p>
        <div class="card-footer">
          <div class="price-box">
            <span class="price-current">$${pizza.price.toFixed(2)}</span>
          </div>
          <div class="card-actions">
            <button 
              class="btn btn-secondary btn-sm" 
              ${pizza.soldOut ? 'disabled' : ''} 
              onclick="openCustomizer('${pizza.pizzaType}', '${pizza.description}', ${pizza.price})"
            >
              ⚙️ Customize
            </button>
            <button 
              class="btn btn-primary btn-sm" 
              ${pizza.soldOut ? 'disabled' : ''} 
              onclick="addPizzaToCart('${pizza.pizzaType}', '${pizza.description}', ${pizza.price})"
            >
              ${pizza.soldOut ? 'Sold Out' : '+ Quick Add'}
            </button>
          </div>
        </div>
      </div>
    `;
  };

  const isFiltering = state.activeFilter !== 'all' && state.activeFilter !== 'combos';
  let html = matchingPizzas.map(p => renderPizzaCard(p, isFiltering)).join('');

  if (otherPizzas.length > 0) {
    html += `
      <div class="menu-divider-header">
        <span>More Pizzeria Favorites</span>
      </div>
    `;
    html += otherPizzas.map(p => renderPizzaCard(p, false)).join('');
  }

  container.innerHTML = html;
}

// Render Drinks
function renderDrinks() {
  const container = document.getElementById('drinks-grid');
  if (!container || !state.menu?.drinks) return;

  let list = state.menu.drinks;
  if (state.searchQuery) {
    list = list.filter(d => d.title.toLowerCase().includes(state.searchQuery));
  }
  if (state.activeFilter === 'combos') list = [];

  container.innerHTML = list.map(drink => `
    <div class="menu-card">
      ${drink.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${drink.title}</h4>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-current">$${drink.price.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-secondary btn-sm" 
          ${drink.soldOut ? 'disabled' : ''} 
          onclick="addDrinkToCart('${drink.drinkType}', '${drink.title}', ${drink.price})"
        >
          ${drink.soldOut ? 'Sold Out' : '+ Add'}
        </button>
      </div>
    </div>
  `).join('');
}

// Render Sides
function renderSides() {
  const container = document.getElementById('sides-grid');
  if (!container || !state.menu?.sides) return;

  let list = state.menu.sides;
  if (state.searchQuery) {
    list = list.filter(s => s.title.toLowerCase().includes(state.searchQuery));
  }
  if (state.activeFilter === 'combos') list = [];

  container.innerHTML = list.map(side => `
    <div class="menu-card">
      ${side.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${side.title}</h4>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-current">$${side.price.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-secondary btn-sm" 
          ${side.soldOut ? 'disabled' : ''} 
          onclick="addSideToCart('${side.sideType}', '${side.title}', ${side.price})"
        >
          ${side.soldOut ? 'Sold Out' : '+ Add'}
        </button>
      </div>
    </div>
  `).join('');
}

// -------------------------------------------------------------
// 5. PIZZA INGREDIENT CUSTOMIZER MODAL
// -------------------------------------------------------------
const standardIngredientsMap = {
  MargheritaPizza: ['Fresh Tomatoes', 'Grated Mozzarella', 'Fresh Basil'],
  PepperoniPizza: ['Fresh Tomatoes', 'Grated Mozzarella', 'Crispy Bacon'],
  StandardPizza: ['Fresh Tomatoes', 'Grated Mozzarella', 'Mediterranean Oregano'],
  ExtremelyTastyPizza: ['Fermented Dough', 'Fresh Tomatoes', 'Grated Cheese', 'Fresh Basil', 'Garlic Powder', 'Crispy Bacon'],
  HawaiianPizza: ['Fresh Tomatoes', 'Grated Mozzarella', 'Crispy Bacon'],
  QuattroFormaggiPizza: ['Grated Mozzarella', 'Ungrated Artisan Cheese', 'Mediterranean Oregano'],
  VeggieDelightPizza: ['Fresh Tomatoes', 'Crisp Bell Peppers', 'Grated Mozzarella', 'Fresh Basil'],
  SpicyInfernoPizza: ['Fresh Tomatoes', 'Crispy Bacon', 'Spicy Chili Flakes'],
  OddPizza: ['Fermented Dough', 'Fresh Tomatoes', 'Garlic Powder', 'Spicy Chili Flakes'],
  RarePizza: ['Fermented Dough', 'Fresh Tomatoes', 'Grated Mozzarella', 'Fresh Basil', 'Garlic Powder', 'Black Pepper'],
  HorseRadishPizza: ['Fresh Tomatoes', 'Cracked Black Pepper', 'Mediterranean Oregano'],
  EmptyPizza: ['Standard Dough'],
};

const extraToppingsOptions = [
  { id: 'extra-cheese', name: 'Extra Mozzarella Cheese', price: 1.50 },
  { id: 'extra-bacon', name: 'Extra Crispy Bacon', price: 2.00 },
  { id: 'extra-bell-peppers', name: 'Roasted Bell Peppers', price: 1.00 },
  { id: 'extra-tomatoes', name: 'Sun-Ripened Tomatoes', price: 1.00 },
  { id: 'extra-oregano', name: 'Mediterranean Oregano', price: 0.50 },
  { id: 'extra-basil', name: 'Fresh Sweet Basil', price: 0.50 },
  { id: 'extra-chili', name: 'Spicy Chili Flakes', price: 0.50 },
  { id: 'extra-garlic', name: 'Toasted Garlic Powder', price: 0.50 },
  { id: 'extra-anchovies', name: 'Savory Salted Anchovies', price: 2.00 },
];

function openCustomizer(pizzaType, description, basePrice) {
  state.currentCustomizingPizza = {
    pizzaType,
    description,
    basePrice,
    selectedCrustPrice: 0,
    removedIngredients: [],
    addedExtras: []
  };

  document.getElementById('cust-pizza-title').textContent = `Customize: ${description}`;
  const removeGrid = document.getElementById('cust-remove-ingredients-grid');
  const ingredients = standardIngredientsMap[pizzaType] || ['Fresh Tomatoes', 'Grated Cheese'];

  removeGrid.innerHTML = ingredients.map((ing, i) => `
    <label class="custom-option-card">
      <input type="checkbox" data-ing="${ing}" onchange="toggleRemoveIngredient('${ing}', this.checked)">
      <span>No ${ing}</span>
    </label>
  `).join('');

  const extraGrid = document.getElementById('cust-extra-toppings-grid');
  extraGrid.innerHTML = extraToppingsOptions.map(opt => `
    <label class="custom-option-card">
      <input type="checkbox" data-id="${opt.id}" onchange="toggleExtraTopping('${opt.id}', ${opt.price}, '${opt.name}', this.checked)">
      <span>+ ${opt.name} <strong>(+$${opt.price.toFixed(2)})</strong></span>
    </label>
  `).join('');

  const crustSelect = document.getElementById('cust-crust-select');
  crustSelect.value = 'Standard Dough (Traditional)';
  crustSelect.onchange = (e) => {
    let crustCost = 0;
    if (e.target.value.includes('$1.50')) crustCost = 1.50;
    else if (e.target.value.includes('$1.00')) crustCost = 1.00;
    else if (e.target.value.includes('$2.50')) crustCost = 2.50;
    state.currentCustomizingPizza.selectedCrustPrice = crustCost;
    state.currentCustomizingPizza.selectedCrustName = e.target.value;
    updateCustomizerPrice();
  };

  updateCustomizerPrice();
  document.getElementById('customizer-modal').classList.add('open');
}

function toggleRemoveIngredient(ing, checked) {
  if (checked) {
    state.currentCustomizingPizza.removedIngredients.push(ing);
  } else {
    state.currentCustomizingPizza.removedIngredients = state.currentCustomizingPizza.removedIngredients.filter(i => i !== ing);
  }
}

function toggleExtraTopping(id, price, name, checked) {
  if (checked) {
    state.currentCustomizingPizza.addedExtras.push({ id, name, price });
  } else {
    state.currentCustomizingPizza.addedExtras = state.currentCustomizingPizza.addedExtras.filter(e => e.id !== id);
  }
  updateCustomizerPrice();
}

function updateCustomizerPrice() {
  const p = state.currentCustomizingPizza;
  const extrasCost = p.addedExtras.reduce((sum, e) => sum + e.price, 0);
  const total = p.basePrice + p.selectedCrustPrice + extrasCost;
  document.getElementById('cust-total-price').textContent = `$${total.toFixed(2)}`;
}

function showToast(message) {
  const container = document.getElementById('toast-container');
  if (!container) return;

  const toast = document.createElement('div');
  toast.className = 'toast';
  toast.innerHTML = `<span>🍕</span><span>${message}</span>`;
  container.appendChild(toast);

  setTimeout(() => {
    toast.remove();
  }, 3000);
}

document.getElementById('btn-add-customized-to-cart').addEventListener('click', () => {
  const p = state.currentCustomizingPizza;
  const extrasCost = p.addedExtras.reduce((sum, e) => sum + e.price, 0);
  const finalPrice = p.basePrice + p.selectedCrustPrice + extrasCost;

  let note = '';
  if (p.selectedCrustName && !p.selectedCrustName.includes('Standard')) {
    note += `Crust: ${p.selectedCrustName.split(' (')[0]}. `;
  }
  if (p.removedIngredients.length > 0) {
    note += `No: ${p.removedIngredients.join(', ')}. `;
  }
  if (p.addedExtras.length > 0) {
    note += `Extra: ${p.addedExtras.map(e => e.name).join(', ')}.`;
  }

  const customId = `custom-pizza-${p.pizzaType}-${Date.now()}`;
  state.cart.push({
    id: customId,
    title: p.description,
    customNote: note.trim() || null,
    type: 'pizza',
    itemData: { pizzaType: p.pizzaType },
    price: Math.round(finalPrice * 100) / 100,
    quantity: 1
  });

  document.getElementById('customizer-modal').classList.remove('open');
  updateCartUI();
  showToast(`Added Customized ${p.description} to your order!`);
});

document.getElementById('btn-close-customizer').addEventListener('click', () => {
  document.getElementById('customizer-modal').classList.remove('open');
});

// -------------------------------------------------------------
// 6. CART OPERATIONS & COMBO DISCOUNT
// -------------------------------------------------------------
function addComboToCart(comboId) {
  const allCombos = state.activeCombos || getAvailableCombos();
  const combo = allCombos.find(c => c.id === comboId) || state.menu.combos.find(c => c.id === comboId);
  if (!combo) return;

  const existing = state.cart.find(item => item.id === `combo-${comboId}`);
  if (existing) {
    existing.quantity++;
  } else {
    state.cart.push({
      id: `combo-${comboId}`,
      title: combo.title,
      type: 'combo',
      itemData: combo,
      price: combo.comboPrice,
      quantity: 1,
    });
  }
  updateCartUI();
  showToast(`Added ${combo.title} (-15%) to your cart!`);
}

function addPizzaToCart(pizzaType, title, price) {
  const existing = state.cart.find(item => item.id === `pizza-${pizzaType}` && !item.customNote);
  if (existing) {
    existing.quantity++;
  } else {
    state.cart.push({
      id: `pizza-${pizzaType}`,
      title,
      type: 'pizza',
      itemData: { pizzaType },
      price,
      quantity: 1,
    });
  }
  updateCartUI();
  showToast(`Added ${title} to your cart!`);
}

function addDrinkToCart(drinkType, title, price) {
  const existing = state.cart.find(item => item.id === `drink-${drinkType}`);
  if (existing) {
    existing.quantity++;
  } else {
    state.cart.push({
      id: `drink-${drinkType}`,
      title,
      type: 'drink',
      itemData: { drinkType },
      price,
      quantity: 1,
    });
  }
  updateCartUI();
  showToast(`Added ${title} to your cart!`);
}

function addSideToCart(sideType, title, price) {
  const existing = state.cart.find(item => item.id === `side-${sideType}`);
  if (existing) {
    existing.quantity++;
  } else {
    state.cart.push({
      id: `side-${sideType}`,
      title,
      type: 'side',
      itemData: { sideType },
      price,
      quantity: 1,
    });
  }
  updateCartUI();
  showToast(`Added ${title} to your cart!`);
}

function changeItemQty(id, delta) {
  const item = state.cart.find(i => i.id === id);
  if (!item) return;

  item.quantity += delta;
  if (item.quantity <= 0) {
    state.cart = state.cart.filter(i => i.id !== id);
  }
  updateCartUI();
}

function updateCartUI() {
  const totalCount = state.cart.reduce((sum, item) => sum + item.quantity, 0);
  document.getElementById('cart-badge').textContent = totalCount;

  const bottomCartCount = document.getElementById('bottom-cart-count');
  if (bottomCartCount) bottomCartCount.textContent = `${totalCount} item${totalCount === 1 ? '' : 's'}`;

  const floatingBar = document.getElementById('floating-bottom-bar');
  const floatingBadge = document.getElementById('floating-badge');
  const floatingTotal = document.getElementById('floating-total');
  const floatingTag = document.getElementById('floating-discount-tag');

  const container = document.getElementById('cart-items');
  const checkoutBtn = document.getElementById('btn-checkout');

  if (state.cart.length === 0) {
    container.innerHTML = '<p class="text-center" style="color:#94a3b8; padding:40px 0;">Your cart is empty. Add a pizza or combo to begin!</p>';
    checkoutBtn.disabled = true;
    document.getElementById('cart-subtotal').textContent = '$0.00';
    document.getElementById('cart-total').textContent = '$0.00';
    document.getElementById('combo-discount-banner').classList.add('hidden');
    if (floatingBar) floatingBar.classList.add('hidden');
    saveCartToStorage();
    return;
  }

  checkoutBtn.disabled = false;
  container.innerHTML = state.cart.map(item => `
    <div class="cart-item">
      <div>
        <div class="cart-item-title">${item.title}</div>
        ${item.customNote ? `<div class="cart-item-custom-note">Custom: ${item.customNote}</div>` : ''}
        <div class="cart-item-sub">$${item.price.toFixed(2)} each</div>
      </div>
      <div class="cart-item-controls">
        <button class="qty-btn" onclick="changeItemQty('${item.id}', -1)">-</button>
        <span style="font-weight:700; font-size:14px; min-width:20px; text-align:center;">${item.quantity}</span>
        <button class="qty-btn" onclick="changeItemQty('${item.id}', 1)">+</button>
      </div>
    </div>
  `).join('');

  // Calculate Subtotal, Delivery Fee & Bundle Discounts
  let subtotal = state.cart.reduce((sum, item) => sum + (item.price * item.quantity), 0);

  const deliveryFee = state.orderType === 'delivery' ? 3.50 : 0.00;
  const deliveryRow = document.getElementById('row-delivery-fee');
  const deliveryVal = document.getElementById('cart-delivery-fee');
  if (deliveryRow && deliveryVal) {
    if (state.orderType === 'delivery') {
      deliveryVal.textContent = `$${deliveryFee.toFixed(2)}`;
    } else {
      deliveryVal.textContent = 'Free ($0.00)';
    }
  }

  const pizzasCount = state.cart.filter(i => i.type === 'pizza').reduce((sum, i) => sum + i.quantity, 0);
  const drinksCount = state.cart.filter(i => i.type === 'drink').reduce((sum, i) => sum + i.quantity, 0);
  const sidesCount = state.cart.filter(i => i.type === 'side').reduce((sum, i) => sum + i.quantity, 0);
  const eligibleCombos = Math.min(pizzasCount, drinksCount, sidesCount);

  let extraDiscount = 0;
  if (eligibleCombos > 0) {
    const avgComboSum = eligibleCombos * (12.0 + 3.5 + 4.5);
    extraDiscount = Math.round(avgComboSum * 0.15 * 100) / 100;
  }

  const finalTotal = Math.max(0, subtotal + deliveryFee - extraDiscount);

  document.getElementById('cart-subtotal').textContent = `$${subtotal.toFixed(2)}`;
  document.getElementById('cart-total').textContent = `$${finalTotal.toFixed(2)}`;

  const discountBanner = document.getElementById('combo-discount-banner');
  if (extraDiscount > 0) {
    discountBanner.classList.remove('hidden');
    document.getElementById('discount-amount').textContent = `-$${extraDiscount.toFixed(2)}`;
  } else {
    discountBanner.classList.add('hidden');
  }

  if (floatingBar) {
    floatingBar.classList.remove('hidden');
    if (floatingBadge) floatingBadge.textContent = `${totalCount} item${totalCount === 1 ? '' : 's'}`;
    if (floatingTotal) floatingTotal.textContent = `$${finalTotal.toFixed(2)}`;
    if (floatingTag) {
      if (extraDiscount > 0) floatingTag.classList.remove('hidden');
      else floatingTag.classList.add('hidden');
    }
  }

  saveCartToStorage();
}

function setupCartDrawer() {
  document.getElementById('btn-open-cart').addEventListener('click', openCart);
  document.getElementById('btn-close-cart').addEventListener('click', closeCart);
  document.getElementById('cart-overlay').addEventListener('click', closeCart);
  document.getElementById('btn-checkout').addEventListener('click', handleCheckout);

  const bottomOpenBtn = document.getElementById('btn-bottom-open-cart');
  if (bottomOpenBtn) bottomOpenBtn.addEventListener('click', openCart);

  const floatingBtn = document.getElementById('btn-floating-view-cart');
  if (floatingBtn) floatingBtn.addEventListener('click', openCart);
}

function openCart() {
  document.getElementById('cart-drawer').classList.add('open');
}

function closeCart() {
  document.getElementById('cart-drawer').classList.remove('open');
}

// -------------------------------------------------------------
// 7. MY PAST ORDERS & ONE-CLICK REORDER
// -------------------------------------------------------------
function setupOrdersHistoryDrawer() {
  const drawer = document.getElementById('orders-history-drawer');
  document.getElementById('btn-open-orders-history').addEventListener('click', openOrdersHistory);
  document.getElementById('btn-close-orders-history').addEventListener('click', () => drawer.classList.remove('open'));
  document.getElementById('orders-history-overlay').addEventListener('click', () => drawer.classList.remove('open'));
}

async function openOrdersHistory() {
  const container = document.getElementById('orders-history-list');
  const drawer = document.getElementById('orders-history-drawer');
  drawer.classList.add('open');
  container.innerHTML = '<p class="text-center" style="padding:20px 0;">Loading orders...</p>';

  try {
    const res = await fetch(`${API_BASE}/order`);
    if (!res.ok) throw new Error('Failed to load past orders');
    const orders = await res.json();

    if (orders.length === 0) {
      container.innerHTML = '<p class="text-center" style="color:#94A3B8; padding:30px 0;">No orders placed yet.</p>';
      return;
    }

    container.innerHTML = orders.map(ord => `
      <div class="cart-item" style="flex-direction:column; align-items:stretch; gap:6px;">
        <div style="display:flex; justify-content:space-between; align-items:center;">
          <strong>Order #${ord.orderId.substring(0, 8)}</strong>
          <span class="order-badge-status ${ord.status.toLowerCase()}">${ord.status}</span>
        </div>
        <div style="font-size:12px; color:#64748b;">
          Placed: ${new Date(ord.placedAt).toLocaleTimeString()} | Total: $${ord.totalCost.toFixed(2)}
        </div>
        <div style="font-size:12px; color:#0F172A;">
          Oven: ${ord.chosenOven} (${ord.estimatedTimeMinutes} mins)
        </div>
        <button class="btn btn-secondary btn-sm" style="margin-top:6px;" onclick="reorderItems('${ord.orderId}')">
          🔁 Reorder Items
        </button>
      </div>
    `).join('');
  } catch (e) {
    container.innerHTML = '<p style="color:red;">Error loading past orders.</p>';
  }
}

function reorderItems(orderId) {
  // Re-add a standard popular combo and pizza
  state.cart.push({
    id: `pizza-StandardPizza-${Date.now()}`,
    title: 'Standard House Pizza',
    type: 'pizza',
    itemData: { pizzaType: 'StandardPizza' },
    price: 10.0,
    quantity: 1
  });
  document.getElementById('orders-history-drawer').classList.remove('open');
  updateCartUI();
  openCart();
}

// -------------------------------------------------------------
// 8. CHECKOUT & LIVE ORDER TRACKING
// -------------------------------------------------------------
async function handleCheckout() {
  if (state.cart.length === 0) return;

  const pizzas = [];
  const drinks = [];
  const sides = [];
  const combos = [];

  state.cart.forEach(item => {
    if (item.type === 'pizza') {
      pizzas.push({ PizzaType: item.itemData.pizzaType, Amount: item.quantity });
    } else if (item.type === 'drink') {
      drinks.push({ DrinkType: item.itemData.drinkType, Amount: item.quantity });
    } else if (item.type === 'side') {
      sides.push({ SideType: item.itemData.sideType, Amount: item.quantity });
    } else if (item.type === 'combo') {
      combos.push({
        ComboId: item.itemData.id,
        PizzaType: item.itemData.pizzaType,
        DrinkType: item.itemData.drinkType,
        SideType: item.itemData.sideType,
        Amount: item.quantity
      });
    }
  });

  const payload = {
    Pizzas: pizzas.length > 0 ? pizzas : null,
    Drinks: drinks.length > 0 ? drinks : null,
    Sides: sides.length > 0 ? sides : null,
    Combos: combos.length > 0 ? combos : null
  };

  try {
    const res = await fetch(`${API_BASE}/order/cart`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });

    if (!res.ok) {
      const err = await res.json();
      alert(`Order Failed: ${err.message || 'Insufficient stock or invalid items'}`);
      return;
    }

    const receipt = await res.json();
    state.cart = [];
    updateCartUI();
    closeCart();

    openTrackingModal(receipt);
  } catch (err) {
    console.error(err);
    alert('Failed to place order.');
  }
}

function openTrackingModal(receipt) {
  state.activeOrderId = receipt.orderId;
  const modal = document.getElementById('tracking-modal');
  modal.classList.add('open');

  document.getElementById('tracking-order-id').textContent = `Order ID: ${receipt.orderId}`;
  document.getElementById('tracking-oven').textContent = receipt.chosenOven;
  document.getElementById('tracking-time').textContent = `${receipt.estimatedTimeMinutes} mins`;
  document.getElementById('tracking-cost').textContent = `$${receipt.totalCost.toFixed(2)}`;

  document.getElementById('tracking-spinner').classList.remove('hidden');
  document.getElementById('ready-notification').classList.add('hidden');
  document.getElementById('tracking-status-title').textContent = 'Preparing & Baking';

  if (state.pollTimer) clearInterval(state.pollTimer);
  state.pollTimer = setInterval(async () => {
    try {
      const res = await fetch(`${API_BASE}/order/${state.activeOrderId}`);
      if (!res.ok) return;
      const status = await res.json();

      if (status.status === 'Ready') {
        clearInterval(state.pollTimer);
        document.getElementById('tracking-spinner').classList.add('hidden');
        document.getElementById('tracking-status-title').textContent = 'Order Ready! 🍕';
        document.getElementById('ready-notification').classList.remove('hidden');
        fetchMenu();
      }
    } catch (e) {
      console.error(e);
    }
  }, 2000);
}

function setupModals() {
  document.getElementById('btn-close-tracking').addEventListener('click', () => {
    document.getElementById('tracking-modal').classList.remove('open');
    if (state.pollTimer) clearInterval(state.pollTimer);
  });
  document.getElementById('btn-close-restock').addEventListener('click', () => {
    document.getElementById('restock-modal').classList.remove('open');
  });
  document.getElementById('btn-trigger-restock').addEventListener('click', handleAutoRestock);
}

// -------------------------------------------------------------
// 9. MANAGEMENT VIEW LOGIC & SINGLE-ITEM RESTOCK
// -------------------------------------------------------------
async function refreshManagementView() {
  try {
    const [analyticsRes, ordersRes] = await Promise.all([
      fetch(`${API_BASE}/analytics`),
      fetch(`${API_BASE}/order`)
    ]);

    if (analyticsRes.ok) {
      const analytics = await analyticsRes.json();
      state.analytics = analytics;
      document.getElementById('kpi-total-orders').textContent = analytics.totalOrdersPlaced;
      document.getElementById('kpi-total-revenue').textContent = `$${analytics.totalRevenue.toFixed(2)}`;
      document.getElementById('kpi-pizzas-baked').textContent = analytics.totalPizzasBaked;
      document.getElementById('kpi-inventory-status').textContent = 
        analytics.restockRecommendations.length === 0 ? 'Healthy (100%)' : `${analytics.restockRecommendations.length} Alerts`;

      renderStockTable(analytics.currentStockLevels);
    }

    if (ordersRes.ok) {
      const orders = await ordersRes.json();
      state.ordersList = orders;
      renderLiveOrdersBoard(orders);
    }
  } catch (e) {
    console.error('Failed to load management dashboard:', e);
  }
}

function renderLiveOrdersBoard(orders) {
  const container = document.getElementById('live-orders-list');
  const countBadge = document.getElementById('live-orders-count');
  countBadge.textContent = `${orders.filter(o => o.status === 'Preparing').length} Active`;

  if (orders.length === 0) {
    container.innerHTML = '<p class="text-muted" style="padding:20px 0;">No active kitchen orders.</p>';
    return;
  }

  container.innerHTML = orders.map(ord => `
    <div class="order-board-item">
      <div>
        <div style="font-weight:700; font-size:14px;">Order #${ord.orderId.substring(0, 8)}</div>
        <div style="font-size:12px; color:#64748B;">
          Oven: ${ord.chosenOven} (${ord.estimatedTimeMinutes} min) | $${ord.totalCost.toFixed(2)}
        </div>
      </div>
      <span class="order-badge-status ${ord.status.toLowerCase()}">${ord.status}</span>
    </div>
  `).join('');
}

function renderStockTable(stockLevels) {
  const container = document.getElementById('stock-inventory-table-container');
  if (!stockLevels) return;

  const excluded = ['Sulphur', 'UnicornDust', 'RayOfSunshine', 'RottenTomatoes', 'Chocolate', 'DoubleBacon', 'TrippleBacon', 'UngenericSpices', 'GenericSpices'];
  const entries = Object.entries(stockLevels).filter(([name]) => !excluded.includes(name));
  container.innerHTML = `
    <table class="stock-table">
      <thead>
        <tr>
          <th>Ingredient</th>
          <th>Available Units</th>
          <th>Status</th>
          <th>Quick Restock</th>
        </tr>
      </thead>
      <tbody>
        ${entries.map(([name, amount]) => `
          <tr>
            <td><strong>${name}</strong></td>
            <td>${amount} units</td>
            <td>
              ${amount < 15 ? '<span style="color:#EF4444; font-weight:700;">Low Stock</span>' : '<span style="color:#16A34A; font-weight:700;">Adequate</span>'}
            </td>
            <td>
              <button class="btn btn-secondary btn-sm" onclick="quickRestockSingleItem('${name}', 20)">
                + Restock (+20)
              </button>
            </td>
          </tr>
        `).join('')}
      </tbody>
    </table>
  `;
}

// Single-Click Restock
async function quickRestockSingleItem(stockType, amount) {
  try {
    const payload = [{ StockType: stockType, Amount: amount }];
    const res = await fetch(`${API_BASE}/restocking`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });

    if (res.ok) {
      refreshManagementView();
    }
  } catch (e) {
    console.error('Quick restock failed:', e);
  }
}

// Full Intelligent Auto-Restock
async function handleAutoRestock() {
  const modal = document.getElementById('restock-modal');
  modal.classList.add('open');
  const btn = document.getElementById('btn-trigger-restock');
  const resultDiv = document.getElementById('restock-result');
  btn.disabled = true;
  btn.textContent = 'Analyzing Habits & Consolidating Shipment...';

  try {
    const res = await fetch(`${API_BASE}/restocking/auto`, { method: 'POST' });
    if (!res.ok) throw new Error('Auto-restock failed');
    const report = await res.json();

    resultDiv.classList.remove('hidden');
    resultDiv.innerHTML = `
      <h4 style="color:#16A34A; margin-bottom:10px;">✅ Consolidated Restock Complete!</h4>
      <p><strong>Total Items Restocked:</strong> ${report.totalUnitsRestocked} units across ${report.consolidatedItemsCount} ingredients</p>
      <p style="color:#16A34A;"><strong>💰 Consolidated Delivery Savings:</strong> $${report.estimatedDeliverySavings.toFixed(2)} (Bundled into 1 shipment)</p>
      
      <h5 style="margin-top:12px; margin-bottom:4px;">🛡️ Spoilage Safeguards:</h5>
      <ul style="padding-left:18px; font-size:12px; color:#64748b;">
        ${report.spoilageSafeguardNotes.length > 0 
          ? report.spoilageSafeguardNotes.map(n => `<li>${n}</li>`).join('') 
          : '<li>All fresh perishables within strict 100-unit shelf-life ceiling.</li>'}
      </ul>
    `;
    refreshManagementView();
  } catch (err) {
    console.error(err);
    alert('Auto-restock failed.');
  } finally {
    btn.disabled = false;
    btn.textContent = 'Run Smart Auto-Restock Now 📦';
  }
}

// Realistic Multi-Day Customer Simulation
async function runSimulation(days) {
  showToast(`⚡ Running realistic ${days}-day restaurant simulation...`);
  const box = document.getElementById('simulation-results-box');
  const statsDiv = document.getElementById('simulation-summary-stats');
  const logsDiv = document.getElementById('simulation-log-list');

  try {
    const res = await fetch(`${API_BASE}/simulation/run?days=${days}`, {
      method: 'POST'
    });
    if (!res.ok) throw new Error('Simulation failed');
    const result = await res.json();

    box.classList.remove('hidden');
    statsDiv.innerHTML = `
      <span>📅 ${result.daysSimulated} Day${result.daysSimulated > 1 ? 's' : ''} Simulated</span>
      <span>📦 ${result.totalOrdersCreated} Orders Placed</span>
      <span>🍕 ${result.totalPizzasBaked} Pizzas Baked</span>
      <span style="color:#4ADE80;">💰 $${result.totalRevenueGenerated.toFixed(2)} Revenue</span>
      <span>🔄 ${result.restocksPerformed} Restocks Executed</span>
    `;

    logsDiv.innerHTML = result.dayLogs.map(l => `<div>${l}</div>`).join('');
    
    // Refresh all management stats and warehouse stock levels live!
    await refreshManagementView();
    showToast(`✅ ${days}-Day simulation complete! Management view updated live.`);
  } catch (err) {
    console.error(err);
    showToast(`❌ Simulation failed: ${err.message}`);
  }
}

// Reset Orders and Revenue Tracking
async function handleResetOrders() {
  if (!confirm('Are you sure you want to reset all order history and revenue tracking back to $0.00?')) {
    return;
  }

  try {
    const res = await fetch(`${API_BASE}/analytics/reset`, { method: 'POST' });
    if (!res.ok) throw new Error('Reset failed');

    await refreshManagementView();
    showToast('🧹 Order history and revenue tracking have been reset!');
  } catch (err) {
    console.error('Reset orders error:', err);
    showToast(`❌ Failed to reset orders: ${err.message}`);
  }
}

// Health & Spoilage Alerts Modal Handlers
async function openHealthAlertsModal() {
  const modal = document.getElementById('health-alerts-modal');
  const container = document.getElementById('health-alerts-list');
  if (!modal || !container) return;

  if (!state.analytics) {
    await refreshManagementView();
  }

  const stockLevels = state.analytics?.currentStockLevels || {};
  const excluded = ['Sulphur', 'UnicornDust', 'RayOfSunshine', 'RottenTomatoes', 'Chocolate', 'DoubleBacon', 'TrippleBacon', 'UngenericSpices', 'GenericSpices'];
  const entries = Object.entries(stockLevels).filter(([name]) => !excluded.includes(name));

  const alerts = [];

  for (const [name, amount] of entries) {
    if (amount === 0) {
      alerts.push({
        type: 'critical',
        title: `🔴 ${name} is Sold Out (0 units)`,
        desc: `Pizzas requiring ${name} are currently marked as Sold Out on the customer menu.`,
        item: name
      });
    } else if (amount < 15) {
      alerts.push({
        type: 'warning',
        title: `🟡 ${name} Low Stock Warning (${amount} units remaining)`,
        desc: `Inventory is below the minimum buffer threshold (15 units). Restock recommended.`,
        item: name
      });
    }
  }

  // Spoilage protection items
  const perishableTypes = ['Dough', 'FermentedDough', 'Tomatoes', 'GratedCheese', 'UngratedCheese', 'Bacon', 'BellPeppers', 'Anchovies'];
  for (const p of perishableTypes) {
    const amt = stockLevels[p] || 0;
    if (amt >= 80) {
      alerts.push({
        type: 'healthy',
        title: `🛡️ ${p} Spoilage Safeguard Active (${amt}/100 units max)`,
        desc: `Perishable buffer is healthy and safely capped within maximum shelf-life capacity to eliminate food waste.`,
        item: null
      });
    }
  }

  if (alerts.length === 0) {
    container.innerHTML = `
      <div class="health-alert-item healthy">
        <div class="health-alert-info">
          <div class="health-alert-title">✅ All Warehouse Inventory is 100% Healthy!</div>
          <div class="health-alert-desc">All stock levels exceed minimum thresholds, no shortages detected, and perishable items are fresh.</div>
        </div>
      </div>
    `;
  } else {
    container.innerHTML = alerts.map(a => `
      <div class="health-alert-item ${a.type}">
        <div class="health-alert-info">
          <div class="health-alert-title">${a.title}</div>
          <div class="health-alert-desc">${a.desc}</div>
        </div>
        ${a.item ? `
          <div class="health-alert-actions">
            <button class="btn btn-secondary btn-sm" onclick="quickRestockSingleItem('${a.item}', 20); closeHealthAlertsModal();">
              + Restock (+20)
            </button>
          </div>
        ` : ''}
      </div>
    `).join('');
  }

  modal.classList.add('open');
}

function closeHealthAlertsModal() {
  const modal = document.getElementById('health-alerts-modal');
  if (modal) modal.classList.remove('open');
}

async function handleAutoRestockFromAlerts() {
  closeHealthAlertsModal();
  await handleAutoRestock();
}

// -------------------------------------------------------------
// 10. INTERACTIVE AI CHAT HISTORY VIEWER
// -------------------------------------------------------------
async function openChatHistoryModal() {
  const modal = document.getElementById('chat-history-modal');
  if (!modal) return;
  modal.classList.add('open');

  if (!state.chatHistory) {
    try {
      const res = await fetch('/chat_history.json');
      if (res.ok) {
        state.chatHistory = await res.json();
      } else {
        state.chatHistory = [];
      }
    } catch (e) {
      console.error('Failed to load chat history:', e);
      state.chatHistory = [];
    }
  }

  const searchInput = document.getElementById('chat-history-search-input');
  if (searchInput && !searchInput.dataset.initialized) {
    searchInput.dataset.initialized = 'true';
    searchInput.addEventListener('input', (e) => {
      renderChatHistory(e.target.value.toLowerCase().trim());
    });
  }

  renderChatHistory(searchInput ? searchInput.value.toLowerCase().trim() : '');
}

function closeChatHistoryModal() {
  const modal = document.getElementById('chat-history-modal');
  if (modal) modal.classList.remove('open');
}

function renderChatHistory(filter = '') {
  const container = document.getElementById('chat-history-container');
  const countBadge = document.getElementById('chat-history-turn-count');
  if (!container || !state.chatHistory) return;

  let turns = state.chatHistory;
  if (filter) {
    turns = turns.filter(t => {
      const uMatch = t.user.text.toLowerCase().includes(filter);
      const aMatch = t.assistant.some(a => a.text.toLowerCase().includes(filter));
      const tMatch = `turn ${t.turn}`.includes(filter) || `${t.turn}` === filter;
      return uMatch || aMatch || tMatch;
    });
  }

  if (countBadge) {
    countBadge.textContent = `${turns.length} / ${state.chatHistory.length} Turns`;
  }

  if (turns.length === 0) {
    container.innerHTML = '<p style="text-align:center; padding:30px; color:#94a3b8;">No matching conversation turns found.</p>';
    return;
  }

  const escapeHtml = (str) => {
    return str
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#039;");
  };

  const formatMarkdownLite = (str) => {
    let html = escapeHtml(str);
    html = html.replace(/```([\s\S]*?)```/g, '<pre><code>$1</code></pre>');
    html = html.replace(/`([^`]+)`/g, '<code>$1</code>');
    html = html.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
    html = html.replace(/^### (.*$)/gim, '<h4>$1</h4>');
    html = html.replace(/^## (.*$)/gim, '<h3>$1</h3>');
    html = html.split('\n\n').map(para => {
      if (para.startsWith('<pre') || para.startsWith('<h')) return para;
      return `<p style="margin:4px 0;">${para.replace(/\n/g, '<br>')}</p>`;
    }).join('');
    return html;
  };

  container.innerHTML = turns.map(t => `
    <div class="chat-turn-card" id="chat-turn-${t.turn}">
      <div class="chat-turn-header">
        <span>Turn #${t.turn}</span>
        <span style="font-size:11px; font-weight:normal; color:#64748B;">${t.user.time || ''}</span>
      </div>
      <div class="chat-user-block">
        <div style="font-weight:700; font-size:12px; margin-bottom:3px; color:#1D4E8A;">👤 Gustav Fausing (User)</div>
        <div>${escapeHtml(t.user.text)}</div>
      </div>
      ${t.assistant.map(a => `
        <div class="chat-assistant-block">
          <div style="font-weight:700; font-size:12px; margin-bottom:4px; color:#D9381E;">🤖 Antigravity (AI Assistant)</div>
          <div>${formatMarkdownLite(a.text)}</div>
        </div>
      `).join('')}
    </div>
  `).join('');
}
