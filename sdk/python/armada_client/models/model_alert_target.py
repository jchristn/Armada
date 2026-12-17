from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_alert_rule_result import ModelAlertRuleResult


T = TypeVar("T", bound="ModelAlertTarget")

_WIRE_NAMES = camel_names(
    "ProfileId",
    "RevisionGroup",
    "EmployeeName",
    "Missions",
    "Attempts",
    "Rules",
    "TenantId",
    "Model",
    "VesselId",
    "VesselName",
)


@_attrs_define
class ModelAlertTarget:
    """
    Attributes:
        profile_id (str):
        revision_group (str):
        employee_name (str):
        missions (int):
        attempts (int):
        rules (list[ModelAlertRuleResult]):
        tenant_id (None | str | Unset):
        model (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
    """

    profile_id: str
    revision_group: str
    employee_name: str
    missions: int
    attempts: int
    rules: list[ModelAlertRuleResult]
    tenant_id: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        profile_id = self.profile_id

        revision_group = self.revision_group

        employee_name = self.employee_name

        missions = self.missions

        attempts = self.attempts

        rules = []
        for rules_item_data in self.rules:
            rules_item = rules_item_data.to_dict()
            rules.append(rules_item)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ProfileId": profile_id,
                "RevisionGroup": revision_group,
                "EmployeeName": employee_name,
                "Missions": missions,
                "Attempts": attempts,
                "Rules": rules,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if model is not UNSET:
            field_dict["Model"] = model
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert_rule_result import ModelAlertRuleResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        profile_id = d.pop("ProfileId")

        revision_group = d.pop("RevisionGroup")

        employee_name = d.pop("EmployeeName")

        missions = d.pop("Missions")

        attempts = d.pop("Attempts")

        rules = []
        _rules = d.pop("Rules")
        for rules_item_data in _rules:
            rules_item = ModelAlertRuleResult.from_dict(rules_item_data)

            rules.append(rules_item)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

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

        model_alert_target = cls(
            profile_id=profile_id,
            revision_group=revision_group,
            employee_name=employee_name,
            missions=missions,
            attempts=attempts,
            rules=rules,
            tenant_id=tenant_id,
            model=model,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
        )

        model_alert_target.additional_properties = d
        return model_alert_target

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
