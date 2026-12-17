from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.usage_cost import UsageCost
    from ..models.usage_series_point import UsageSeriesPoint


T = TypeVar("T", bound="UsageSeries")

_WIRE_NAMES = camel_names(
    "Points",
    "Provider",
    "AccountKey",
    "HostId",
    "LoginId",
    "LoginName",
    "AccountEmail",
    "Runtime",
    "Window",
    "Model",
    "CostCurrency",
    "EstimatedCost",
    "Cost",
)


@_attrs_define
class UsageSeries:
    """
    Attributes:
        points (list[UsageSeriesPoint]):
        provider (None | str | Unset):
        account_key (None | str | Unset):
        host_id (None | str | Unset):
        login_id (None | str | Unset):
        login_name (None | str | Unset):
        account_email (None | str | Unset):
        runtime (None | str | Unset):
        window (None | str | Unset):
        model (None | str | Unset):
        cost_currency (None | str | Unset):
        estimated_cost (float | None | Unset):
        cost (None | Unset | UsageCost):
    """

    points: list[UsageSeriesPoint]
    provider: None | str | Unset = UNSET
    account_key: None | str | Unset = UNSET
    host_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    login_name: None | str | Unset = UNSET
    account_email: None | str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    window: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    cost_currency: None | str | Unset = UNSET
    estimated_cost: float | None | Unset = UNSET
    cost: None | Unset | UsageCost = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        points = []
        for points_item_data in self.points:
            points_item = points_item_data.to_dict()
            points.append(points_item)

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        else:
            provider = self.provider

        account_key: None | str | Unset
        if isinstance(self.account_key, Unset):
            account_key = UNSET
        else:
            account_key = self.account_key

        host_id: None | str | Unset
        if isinstance(self.host_id, Unset):
            host_id = UNSET
        else:
            host_id = self.host_id

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        login_name: None | str | Unset
        if isinstance(self.login_name, Unset):
            login_name = UNSET
        else:
            login_name = self.login_name

        account_email: None | str | Unset
        if isinstance(self.account_email, Unset):
            account_email = UNSET
        else:
            account_email = self.account_email

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        window: None | str | Unset
        if isinstance(self.window, Unset):
            window = UNSET
        else:
            window = self.window

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        cost_currency: None | str | Unset
        if isinstance(self.cost_currency, Unset):
            cost_currency = UNSET
        else:
            cost_currency = self.cost_currency

        estimated_cost: float | None | Unset
        if isinstance(self.estimated_cost, Unset):
            estimated_cost = UNSET
        else:
            estimated_cost = self.estimated_cost

        cost: dict[str, Any] | None | Unset
        if isinstance(self.cost, Unset):
            cost = UNSET
        elif isinstance(self.cost, UsageCost):
            cost = self.cost.to_dict()
        else:
            cost = self.cost

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Points": points,
            }
        )
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if account_key is not UNSET:
            field_dict["AccountKey"] = account_key
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if login_name is not UNSET:
            field_dict["LoginName"] = login_name
        if account_email is not UNSET:
            field_dict["AccountEmail"] = account_email
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if window is not UNSET:
            field_dict["Window"] = window
        if model is not UNSET:
            field_dict["Model"] = model
        if cost_currency is not UNSET:
            field_dict["CostCurrency"] = cost_currency
        if estimated_cost is not UNSET:
            field_dict["EstimatedCost"] = estimated_cost
        if cost is not UNSET:
            field_dict["Cost"] = cost

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415
        from ..models.usage_series_point import UsageSeriesPoint  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        points = []
        _points = d.pop("Points")
        for points_item_data in _points:
            points_item = UsageSeriesPoint.from_dict(points_item_data)

            points.append(points_item)

        def _parse_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_account_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_key = _parse_account_key(d.pop("AccountKey", UNSET))

        def _parse_host_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_id = _parse_host_id(d.pop("HostId", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_login_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_name = _parse_login_name(d.pop("LoginName", UNSET))

        def _parse_account_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_email = _parse_account_email(d.pop("AccountEmail", UNSET))

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_window(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        window = _parse_window(d.pop("Window", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_cost_currency(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cost_currency = _parse_cost_currency(d.pop("CostCurrency", UNSET))

        def _parse_estimated_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        estimated_cost = _parse_estimated_cost(d.pop("EstimatedCost", UNSET))

        def _parse_cost(data: object) -> None | Unset | UsageCost:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cost_type_0 = UsageCost.from_dict(data)

                return cost_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageCost, data)

        cost = _parse_cost(d.pop("Cost", UNSET))

        usage_series = cls(
            points=points,
            provider=provider,
            account_key=account_key,
            host_id=host_id,
            login_id=login_id,
            login_name=login_name,
            account_email=account_email,
            runtime=runtime,
            window=window,
            model=model,
            cost_currency=cost_currency,
            estimated_cost=estimated_cost,
            cost=cost,
        )

        usage_series.additional_properties = d
        return usage_series

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
