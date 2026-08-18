// Pizza Place Client Application
const API_BASE = '/api';

// State
const state = {
  menu: null,
  cart: [], // { id, title, type: 'combo'|'pizza'|'drink'|'side', itemData, price, quantity }
  activeOrderId: null,
  pollTimer: null,
};

// Initialize Application
document.addEventListener('DOMContentLoaded', () => {
  loadCartFromStorage();
  setupNavigation();
  setupCartDrawer();
  setupModals();
  fetchMenu();
});

window.addEventListener('beforeunload', () => {
  if (state.pollTimer) clearInterval(state.pollTimer);
});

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

// Category Navigation
function setupNavigation() {
  const tabs = document.querySelectorAll('.nav-tab');
  tabs.forEach(tab => {
    tab.addEventListener('click', () => {
      tabs.forEach(t => t.classList.remove('active'));
      tab.classList.add('active');
      const targetId = tab.getAttribute('data-target');
      const section = document.getElementById(targetId);
      if (section) {
        section.scrollIntoView({ behavior: 'smooth' });
      }
    });
  });
}

// Fetch Full Menu
async function fetchMenu() {
  try {
    const res = await fetch(`${API_BASE}/menu/full`);
    if (!res.ok) throw new Error('Failed to fetch menu');
    state.menu = await res.json();
    renderCombos();
    renderPizzas();
    renderDrinks();
    renderSides();
  } catch (err) {
    console.error(err);
    alert('Unable to load menu. Please make sure the backend server is running.');
  }
}

// Render Featured Combos (AT THE TOP OF MENU!)
function renderCombos() {
  const container = document.getElementById('combos-grid');
  if (!container || !state.menu?.combos) return;

  container.innerHTML = state.menu.combos.map(combo => `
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
          class="btn btn-primary" 
          ${combo.soldOut ? 'disabled' : ''} 
          onclick="addComboToCart('${combo.id}')"
        >
          ${combo.soldOut ? 'Sold Out' : '+ Add Combo'}
        </button>
      </div>
    </div>
  `).join('');
}

// Render Pizzas
function renderPizzas() {
  const container = document.getElementById('pizzas-grid');
  const title = document.getElementById('pizza-menu-title');
  if (title && state.menu?.menuTitle) {
    title.textContent = `${state.menu.menuTitle} — Freshly baked upon order`;
  }
  if (!container || !state.menu?.pizzas) return;

  container.innerHTML = state.menu.pizzas.map(pizza => `
    <div class="menu-card">
      ${pizza.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${pizza.description}</h4>
      <p class="card-desc">Type: ${pizza.pizzaType}</p>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-current">$${pizza.price.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-secondary" 
          ${pizza.soldOut ? 'disabled' : ''} 
          onclick="addPizzaToCart('${pizza.pizzaType}', '${pizza.description}', ${pizza.price})"
        >
          ${pizza.soldOut ? 'Sold Out' : '+ Add Pizza'}
        </button>
      </div>
    </div>
  `).join('');
}

// Render Drinks
function renderDrinks() {
  const container = document.getElementById('drinks-grid');
  if (!container || !state.menu?.drinks) return;

  container.innerHTML = state.menu.drinks.map(drink => `
    <div class="menu-card">
      ${drink.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${drink.title}</h4>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-current">$${drink.price.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-secondary" 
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

  container.innerHTML = state.menu.sides.map(side => `
    <div class="menu-card">
      ${side.soldOut ? '<div class="soldout-badge">SOLD OUT</div>' : ''}
      <h4 class="card-title">${side.title}</h4>
      <div class="card-footer">
        <div class="price-box">
          <span class="price-current">$${side.price.toFixed(2)}</span>
        </div>
        <button 
          class="btn btn-secondary" 
          ${side.soldOut ? 'disabled' : ''} 
          onclick="addSideToCart('${side.sideType}', '${side.title}', ${side.price})"
        >
          ${side.soldOut ? 'Sold Out' : '+ Add'}
        </button>
      </div>
    </div>
  `).join('');
}

// Cart Operations
function addComboToCart(comboId) {
  const combo = state.menu.combos.find(c => c.id === comboId);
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
  openCart();
}

function addPizzaToCart(pizzaType, title, price) {
  const existing = state.cart.find(item => item.id === `pizza-${pizzaType}`);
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
  openCart();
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
  openCart();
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
  openCart();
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

  const container = document.getElementById('cart-items');
  const checkoutBtn = document.getElementById('btn-checkout');

  if (state.cart.length === 0) {
    container.innerHTML = '<p class="text-center" style="color:#94a3b8; padding:40px 0;">Your cart is empty. Add a delicious pizza or combo!</p>';
    checkoutBtn.disabled = true;
    document.getElementById('cart-subtotal').textContent = '$0.00';
    document.getElementById('cart-total').textContent = '$0.00';
    document.getElementById('combo-discount-banner').classList.add('hidden');
    return;
  }

  checkoutBtn.disabled = false;
  container.innerHTML = state.cart.map(item => `
    <div class="cart-item">
      <div>
        <div class="cart-item-title">${item.title}</div>
        <div class="cart-item-sub">$${item.price.toFixed(2)} each</div>
      </div>
      <div class="cart-item-controls">
        <button class="qty-btn" onclick="changeItemQty('${item.id}', -1)">-</button>
        <span style="font-weight:700; font-size:14px; min-width:20px; text-align:center;">${item.quantity}</span>
        <button class="qty-btn" onclick="changeItemQty('${item.id}', 1)">+</button>
      </div>
    </div>
  `).join('');

  // Calculate Combo Bundles and Totals
  let subtotal = state.cart.reduce((sum, item) => sum + (item.price * item.quantity), 0);

  // Check if non-combo items qualify for extra 15% combo savings
  const pizzasCount = state.cart.filter(i => i.type === 'pizza').reduce((sum, i) => sum + i.quantity, 0);
  const drinksCount = state.cart.filter(i => i.type === 'drink').reduce((sum, i) => sum + i.quantity, 0);
  const sidesCount = state.cart.filter(i => i.type === 'side').reduce((sum, i) => sum + i.quantity, 0);
  const eligibleCombos = Math.min(pizzasCount, drinksCount, sidesCount);

  let extraDiscount = 0;
  if (eligibleCombos > 0) {
    // 15% discount on the bundled items
    const avgComboSum = eligibleCombos * (12.0 + 3.5 + 4.5);
    extraDiscount = Math.round(avgComboSum * 0.15 * 100) / 100;
  }

  const finalTotal = Math.max(0, subtotal - extraDiscount);

  document.getElementById('cart-subtotal').textContent = `$${subtotal.toFixed(2)}`;
  document.getElementById('cart-total').textContent = `$${finalTotal.toFixed(2)}`;

  const discountBanner = document.getElementById('combo-discount-banner');
  if (extraDiscount > 0) {
    discountBanner.classList.remove('hidden');
    document.getElementById('discount-amount').textContent = `-$${extraDiscount.toFixed(2)}`;
  } else {
    discountBanner.classList.add('hidden');
  }

  saveCartToStorage();
}

// Drawer & Modal Controls
function setupCartDrawer() {
  const drawer = document.getElementById('cart-drawer');
  document.getElementById('btn-open-cart').addEventListener('click', openCart);
  document.getElementById('btn-close-cart').addEventListener('click', closeCart);
  document.getElementById('cart-overlay').addEventListener('click', closeCart);
  document.getElementById('btn-checkout').addEventListener('click', handleCheckout);
}

function openCart() {
  document.getElementById('cart-drawer').classList.add('open');
}

function closeCart() {
  document.getElementById('cart-drawer').classList.remove('open');
}

function setupModals() {
  // Tracking modal
  document.getElementById('btn-close-tracking').addEventListener('click', () => {
    document.getElementById('tracking-modal').classList.remove('open');
    if (state.pollTimer) clearInterval(state.pollTimer);
  });

  // Restock modal
  const restockModal = document.getElementById('restock-modal');
  document.getElementById('btn-open-restock').addEventListener('click', () => {
    restockModal.classList.add('open');
  });
  document.getElementById('btn-close-restock').addEventListener('click', () => {
    restockModal.classList.remove('open');
  });
  document.getElementById('btn-trigger-restock').addEventListener('click', handleAutoRestock);

  // Analytics modal
  const analyticsModal = document.getElementById('analytics-modal');
  document.getElementById('btn-open-analytics').addEventListener('click', openAnalytics);
  document.getElementById('btn-close-analytics').addEventListener('click', () => {
    analyticsModal.classList.remove('open');
  });
}

// Checkout & Order Placement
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

// Live Order Tracking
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

  // Poll status every 2 seconds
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
        fetchMenu(); // Refresh stock in menu
      }
    } catch (e) {
      console.error(e);
    }
  }, 2000);
}

// Auto-Restock Trigger
async function handleAutoRestock() {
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
      <h4 style="color:#16A34A; margin-bottom:12px;">✅ Consolidated Restock Complete!</h4>
      <p><strong>Total Items Restocked:</strong> ${report.totalUnitsRestocked} units across ${report.consolidatedItemsCount} ingredients</p>
      <p style="color:#16A34A;"><strong>💰 Consolidated Delivery Savings:</strong> $${report.estimatedDeliverySavings.toFixed(2)} (Bundled into 1 supplier shipment)</p>
      
      <h5 style="margin-top:14px; margin-bottom:6px;">🛡️ Freshness & Spoilage Safeguards:</h5>
      <ul style="padding-left:20px; font-size:13px; color:#64748b;">
        ${report.spoilageSafeguardNotes.length > 0 
          ? report.spoilageSafeguardNotes.map(n => `<li>${n}</li>`).join('') 
          : '<li>All fresh perishables within strict 100-unit shelf-life threshold.</li>'}
      </ul>

      <h5 style="margin-top:14px; margin-bottom:6px;">📈 Consumer Demand Priorities:</h5>
      <ul style="padding-left:20px; font-size:13px; color:#64748b;">
        ${report.popularityFactors.map(f => `<li>${f}</li>`).join('')}
      </ul>
    `;
    fetchMenu(); // Refresh menu sold out states
  } catch (err) {
    console.error(err);
    alert('Auto-restock failed.');
  } finally {
    btn.disabled = false;
    btn.textContent = 'Run Smart Auto-Restock Now 📦';
  }
}

// Open Analytics
async function openAnalytics() {
  const modal = document.getElementById('analytics-modal');
  const content = document.getElementById('analytics-content');
  modal.classList.add('open');
  content.innerHTML = '<p>Loading analytics...</p>';

  try {
    const res = await fetch(`${API_BASE}/analytics`);
    if (!res.ok) throw new Error('Failed to fetch analytics');
    const data = await res.json();

    content.innerHTML = `
      <div style="display:grid; grid-template-columns:1fr 1fr; gap:16px; margin-bottom:20px;">
        <div style="background:#F8FAFC; padding:16px; border-radius:12px; border:1px solid #E2E8F0;">
          <div style="font-size:12px; color:#64748B; font-weight:700; text-transform:uppercase;">Total Orders</div>
          <div style="font-size:24px; font-weight:800; color:#0F172A; margin-top:4px;">${data.totalOrdersPlaced}</div>
        </div>
        <div style="background:#F8FAFC; padding:16px; border-radius:12px; border:1px solid #E2E8F0;">
          <div style="font-size:12px; color:#64748B; font-weight:700; text-transform:uppercase;">Total Revenue</div>
          <div style="font-size:24px; font-weight:800; color:#16A34A; margin-top:4px;">$${data.totalRevenue.toFixed(2)}</div>
        </div>
      </div>

      <h4 style="margin-bottom:10px;">🏆 Top-Selling Items</h4>
      <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px; margin-bottom:20px;">
        <div style="background:#F8FAFC; padding:14px; border-radius:8px; border:1px solid #E2E8F0;">
          <strong style="font-size:14px;">Top Pizzas:</strong>
          <ul style="padding-left:18px; margin-top:6px; font-size:13px;">
            ${data.topPizzas.map(p => `<li>${p.name} (${p.quantityOrdered} sold)</li>`).join('')}
          </ul>
        </div>
        <div style="background:#F8FAFC; padding:14px; border-radius:8px; border:1px solid #E2E8F0;">
          <strong style="font-size:14px;">Top Sides & Drinks:</strong>
          <ul style="padding-left:18px; margin-top:6px; font-size:13px;">
            ${data.topSides.slice(0, 2).map(s => `<li>${s.name} (${s.quantityOrdered} sold)</li>`).join('')}
            ${data.topDrinks.slice(0, 1).map(d => `<li>${d.name} (${d.quantityOrdered} sold)</li>`).join('')}
          </ul>
        </div>
      </div>

      <h4 style="margin-bottom:10px;">🔔 Restock Recommendations</h4>
      <ul style="padding-left:20px; font-size:13px; color:#64748B;">
        ${data.restockRecommendations.length > 0 
          ? data.restockRecommendations.map(r => `<li>${r}</li>`).join('') 
          : '<li>All stock levels are currently healthy!</li>'}
      </ul>
    `;
  } catch (err) {
    console.error(err);
    content.innerHTML = '<p style="color:red;">Failed to load analytics.</p>';
  }
}
