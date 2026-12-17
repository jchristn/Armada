from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.usage_cost import UsageCost


T = TypeVar("T", bound="UsageMissionRow")

_WIRE_NAMES = camel_names(
    "MissionId",
    "CompletedUtc",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Estimated",
    "CostCoverage",
    "Title",
    "Status",
    "VesselId",
    "VesselName",
    "CaptainId",
    "CaptainName",
    "MembershipId",
    "AccountKey",
    "HostId",
    "MissionUrl",
    "ReportedCost",
    "CostCurrency",
    "EstimatedCost",
    "Cost",
)


@_attrs_define
class UsageMissionRow:
    """
    Attributes:
        mission_id (str):
        completed_utc (datetime.datetime):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        estimated (bool):
        cost_coverage (float):
        title (None | str | Unset):
        status (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        membership_id (None | str | Unset):
        account_key (None | str | Unset):
        host_id (None | str | Unset):
        mission_url (None | str | Unset):
        reported_cost (float | None | Unset):
        cost_currency (None | str | Unset):
        estimated_cost (float | None | Unset):
        cost (None | Unset | UsageCost):
    """

    mission_id: str
    completed_utc: datetime.datetime
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    estimated: bool
    cost_coverage: float
    title: None | str | Unset = UNSET
    status: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    membership_id: None | str | Unset = UNSET
    account_key: None | str | Unset = UNSET
    host_id: None | str | Unset = UNSET
    mission_url: None | str | Unset = UNSET
    reported_cost: float | None | Unset = UNSET
    cost_currency: None | str | Unset = UNSET
    estimated_cost: float | None | Unset = UNSET
    cost: None | Unset | UsageCost = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        mission_id = self.mission_id

        completed_utc = utc_text(self.completed_utc)

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        estimated = self.estimated

        cost_coverage = self.cost_coverage

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        membership_id: None | str | Unset
        if isinstance(self.membership_id, Unset):
            membership_id = UNSET
        else:
            membership_id = self.membership_id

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

        mission_url: None | str | Unset
        if isinstance(self.mission_url, Unset):
            mission_url = UNSET
        else:
            mission_url = self.mission_url

        reported_cost: float | None | Unset
        if isinstance(self.reported_cost, Unset):
            reported_cost = UNSET
        else:
            reported_cost = self.reported_cost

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
                "MissionId": mission_id,
                "CompletedUtc": completed_utc,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Estimated": estimated,
                "CostCoverage": cost_coverage,
            }
        )
        if title is not UNSET:
            field_dict["Title"] = title
        if status is not UNSET:
            field_dict["Status"] = status
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if membership_id is not UNSET:
            field_dict["MembershipId"] = membership_id
        if account_key is not UNSET:
            field_dict["AccountKey"] = account_key
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if mission_url is not UNSET:
            field_dict["MissionUrl"] = mission_url
        if reported_cost is not UNSET:
            field_dict["ReportedCost"] = reported_cost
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

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        completed_utc = datetime.datetime.fromisoformat(d.pop("CompletedUtc"))

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        estimated = d.pop("Estimated")

        cost_coverage = d.pop("CostCoverage")

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_membership_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        membership_id = _parse_membership_id(d.pop("MembershipId", UNSET))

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

        def _parse_mission_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_url = _parse_mission_url(d.pop("MissionUrl", UNSET))

        def _parse_reported_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        reported_cost = _parse_reported_cost(d.pop("ReportedCost", UNSET))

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

        usage_mission_row = cls(
            mission_id=mission_id,
            completed_utc=completed_utc,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            estimated=estimated,
            cost_coverage=cost_coverage,
            title=title,
            status=status,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            captain_id=captain_id,
            captain_name=captain_name,
            membership_id=membership_id,
            account_key=account_key,
            host_id=host_id,
            mission_url=mission_url,
            reported_cost=reported_cost,
            cost_currency=cost_currency,
            estimated_cost=estimated_cost,
            cost=cost,
        )

        usage_mission_row.additional_properties = d
        return usage_mission_row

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
