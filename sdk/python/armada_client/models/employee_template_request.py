from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput


T = TypeVar("T", bound="EmployeeTemplateRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Title",
    "Description",
    "Category",
    "Duties",
    "Instructions",
    "PromptTemplateName",
    "SuggestedSkills",
    "SuggestedEnvelope",
    "SuggestedRouting",
    "ReportsTo",
)


@_attrs_define
class EmployeeTemplateRequest:
    """
    Attributes:
        name (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        category (None | str | Unset):
        duties (list[DutyEnum] | None | Unset):
        instructions (None | str | Unset):
        prompt_template_name (None | str | Unset):
        suggested_skills (list[str] | None | Unset):
        suggested_envelope (None | str | Unset):
        suggested_routing (list[EmployeeCaptainPriorityInput] | None | Unset):
        reports_to (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    category: None | str | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    instructions: None | str | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    suggested_skills: list[str] | None | Unset = UNSET
    suggested_envelope: None | str | Unset = UNSET
    suggested_routing: list[EmployeeCaptainPriorityInput] | None | Unset = UNSET
    reports_to: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        category: None | str | Unset
        if isinstance(self.category, Unset):
            category = UNSET
        else:
            category = self.category

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        suggested_skills: list[str] | None | Unset
        if isinstance(self.suggested_skills, Unset):
            suggested_skills = UNSET
        elif isinstance(self.suggested_skills, list):
            suggested_skills = self.suggested_skills

        else:
            suggested_skills = self.suggested_skills

        suggested_envelope: None | str | Unset
        if isinstance(self.suggested_envelope, Unset):
            suggested_envelope = UNSET
        else:
            suggested_envelope = self.suggested_envelope

        suggested_routing: list[dict[str, Any]] | None | Unset
        if isinstance(self.suggested_routing, Unset):
            suggested_routing = UNSET
        elif isinstance(self.suggested_routing, list):
            suggested_routing = []
            for suggested_routing_type_0_item_data in self.suggested_routing:
                suggested_routing_type_0_item = suggested_routing_type_0_item_data.to_dict()
                suggested_routing.append(suggested_routing_type_0_item)

        else:
            suggested_routing = self.suggested_routing

        reports_to: None | str | Unset
        if isinstance(self.reports_to, Unset):
            reports_to = UNSET
        else:
            reports_to = self.reports_to

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if category is not UNSET:
            field_dict["Category"] = category
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if suggested_skills is not UNSET:
            field_dict["SuggestedSkills"] = suggested_skills
        if suggested_envelope is not UNSET:
            field_dict["SuggestedEnvelope"] = suggested_envelope
        if suggested_routing is not UNSET:
            field_dict["SuggestedRouting"] = suggested_routing
        if reports_to is not UNSET:
            field_dict["ReportsTo"] = reports_to

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_category(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        category = _parse_category(d.pop("Category", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_suggested_skills(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                suggested_skills_type_0 = cast(list[str], data)

                return suggested_skills_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        suggested_skills = _parse_suggested_skills(d.pop("SuggestedSkills", UNSET))

        def _parse_suggested_envelope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_envelope = _parse_suggested_envelope(d.pop("SuggestedEnvelope", UNSET))

        def _parse_suggested_routing(data: object) -> list[EmployeeCaptainPriorityInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                suggested_routing_type_0 = []
                _suggested_routing_type_0 = data
                for suggested_routing_type_0_item_data in _suggested_routing_type_0:
                    suggested_routing_type_0_item = EmployeeCaptainPriorityInput.from_dict(
                        suggested_routing_type_0_item_data
                    )

                    suggested_routing_type_0.append(suggested_routing_type_0_item)

                return suggested_routing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[EmployeeCaptainPriorityInput] | None | Unset, data)

        suggested_routing = _parse_suggested_routing(d.pop("SuggestedRouting", UNSET))

        def _parse_reports_to(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reports_to = _parse_reports_to(d.pop("ReportsTo", UNSET))

        employee_template_request = cls(
            name=name,
            title=title,
            description=description,
            category=category,
            duties=duties,
            instructions=instructions,
            prompt_template_name=prompt_template_name,
            suggested_skills=suggested_skills,
            suggested_envelope=suggested_envelope,
            suggested_routing=suggested_routing,
            reports_to=reports_to,
        )

        employee_template_request.additional_properties = d
        return employee_template_request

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
